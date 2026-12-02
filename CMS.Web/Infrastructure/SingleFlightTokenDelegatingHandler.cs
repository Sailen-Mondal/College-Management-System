// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: HTTP delegating handler attaching Bearer JWT, X-Correlation-ID, and single-flight refresh lock.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using CMS.Models.Auth;
using CMS.Models.Common;
using Newtonsoft.Json;

namespace CMS.Web.Infrastructure
{
    public class SingleFlightTokenDelegatingHandler : DelegatingHandler
    {
        private static readonly TimeSpan RefreshSkew = TimeSpan.FromSeconds(45);

        private readonly ITokenVault _tokenVault;
        private readonly Func<string> _sessionIdProvider;
        private readonly Func<string> _correlationIdProvider;
        private readonly Uri _apiBaseUri;

        public SingleFlightTokenDelegatingHandler(
            ITokenVault tokenVault,
            Uri apiBaseUri = null,
            Func<string> sessionIdProvider = null,
            Func<string> correlationIdProvider = null,
            HttpMessageHandler innerHandler = null)
        {
            _tokenVault = tokenVault ?? throw new ArgumentNullException(nameof(tokenVault));
            _apiBaseUri = apiBaseUri;
            _sessionIdProvider = sessionIdProvider ?? ResolveSessionIdFromContext;
            _correlationIdProvider = correlationIdProvider ?? ResolveCorrelationIdFromContext;

            if (innerHandler != null)
            {
                InnerHandler = innerHandler;
            }
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            // Capture request-scoped context synchronously before any await with ConfigureAwait(false).
            string correlationId = EnsureCorrelationId(request);
            string sessionId = _sessionIdProvider();

            byte[] bufferedPayload = null;
            KeyValuePair<string, IEnumerable<string>>[] bufferedContentHeaders = null;
            if (request.Content != null)
            {
                bufferedPayload = await request.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                bufferedContentHeaders = request.Content.Headers
                    .Select(h => new KeyValuePair<string, IEnumerable<string>>(h.Key, h.Value.ToArray()))
                    .ToArray();
            }

            string attemptedAccessToken = null;
            if (!string.IsNullOrWhiteSpace(sessionId))
            {
                TokenSessionEntry entry = _tokenVault.Get(sessionId);
                if (entry != null && entry.IsAccessTokenExpiringSoon(RefreshSkew))
                {
                    entry = await RefreshSingleFlightAsync(
                        sessionId,
                        entry.AccessToken,
                        request.RequestUri,
                        correlationId,
                        cancellationToken).ConfigureAwait(false);
                }

                if (entry != null && !string.IsNullOrWhiteSpace(entry.AccessToken))
                {
                    attemptedAccessToken = entry.AccessToken;
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", attemptedAccessToken);
                }
            }

            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.Unauthorized && !string.IsNullOrWhiteSpace(sessionId))
            {
                TokenSessionEntry refreshed = await RefreshSingleFlightAsync(
                    sessionId,
                    attemptedAccessToken,
                    request.RequestUri,
                    correlationId,
                    cancellationToken).ConfigureAwait(false);

                if (refreshed != null &&
                    !string.IsNullOrWhiteSpace(refreshed.AccessToken) &&
                    !string.Equals(refreshed.AccessToken, attemptedAccessToken, StringComparison.Ordinal))
                {
                    response.Dispose();
                    using (HttpRequestMessage retryRequest = CloneRequest(request, bufferedPayload, bufferedContentHeaders))
                    {
                        retryRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
                        return await base.SendAsync(retryRequest, cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            return response;
        }

        private async Task<TokenSessionEntry> RefreshSingleFlightAsync(
            string sessionId,
            string failedOrExpiringAccessToken,
            Uri requestUri,
            string correlationId,
            CancellationToken cancellationToken)
        {
            SemaphoreSlim sessionLock = _tokenVault.GetOrCreateRefreshLock(sessionId);
            await sessionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                TokenSessionEntry latest = _tokenVault.Get(sessionId);
                if (latest == null || string.IsNullOrWhiteSpace(latest.RefreshToken))
                {
                    return null;
                }

                // Another concurrent request already rotated the token while we waited on the lock.
                if (!string.Equals(latest.AccessToken, failedOrExpiringAccessToken, StringComparison.Ordinal) &&
                    !latest.IsAccessTokenExpiringSoon(RefreshSkew))
                {
                    return latest;
                }

                Uri refreshUri = BuildRefreshUri(requestUri);
                RefreshTokenRequestDto payload = new RefreshTokenRequestDto
                {
                    SessionId = sessionId,
                    RefreshToken = latest.RefreshToken
                };

                string jsonBody = JsonConvert.SerializeObject(payload);
                using (HttpRequestMessage refreshRequest = new HttpRequestMessage(HttpMethod.Post, refreshUri))
                {
                    refreshRequest.Headers.TryAddWithoutValidation(SecurityConstants.CorrelationIdHeader, correlationId);
                    refreshRequest.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

                    using (HttpResponseMessage refreshResponse = await base.SendAsync(refreshRequest, cancellationToken).ConfigureAwait(false))
                    {
                        if (!refreshResponse.IsSuccessStatusCode)
                        {
                            if (refreshResponse.StatusCode == HttpStatusCode.Unauthorized ||
                                refreshResponse.StatusCode == HttpStatusCode.Forbidden)
                            {
                                _tokenVault.Remove(sessionId);
                            }

                            return null;
                        }

                        string responseJson = await refreshResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
                        ApiEnvelope<AuthSessionResponseDto> envelope =
                            JsonConvert.DeserializeObject<ApiEnvelope<AuthSessionResponseDto>>(responseJson);

                        if (envelope == null || !envelope.Success || envelope.Data == null ||
                            string.IsNullOrWhiteSpace(envelope.Data.AccessToken))
                        {
                            return null;
                        }

                        TokenSessionEntry updated = new TokenSessionEntry
                        {
                            SessionId = string.IsNullOrWhiteSpace(envelope.Data.SessionId) ? sessionId : envelope.Data.SessionId,
                            AccessToken = envelope.Data.AccessToken,
                            RefreshToken = envelope.Data.RefreshToken,
                            AccessTokenExpiresAtUtc = envelope.Data.AccessTokenExpiresAtUtc,
                            RefreshTokenExpiresAtUtc = envelope.Data.RefreshTokenExpiresAtUtc
                        };

                        _tokenVault.Store(updated);
                        return updated;
                    }
                }
            }
            finally
            {
                sessionLock.Release();
            }
        }

        private Uri BuildRefreshUri(Uri requestUri)
        {
            if (_apiBaseUri != null)
            {
                return new Uri(_apiBaseUri, "api/v1/auth/refresh");
            }

            string authority = requestUri.GetLeftPart(UriPartial.Authority).TrimEnd('/');
            return new Uri(authority + "/api/v1/auth/refresh", UriKind.Absolute);
        }

        private string EnsureCorrelationId(HttpRequestMessage request)
        {
            IEnumerable<string> existing;
            if (request.Headers.TryGetValues(SecurityConstants.CorrelationIdHeader, out existing))
            {
                string first = existing.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(first))
                {
                    return first;
                }
            }

            string correlationId = _correlationIdProvider();
            if (string.IsNullOrWhiteSpace(correlationId))
            {
                correlationId = Guid.NewGuid().ToString("N");
            }

            request.Headers.TryAddWithoutValidation(SecurityConstants.CorrelationIdHeader, correlationId);
            return correlationId;
        }

        private static HttpRequestMessage CloneRequest(
            HttpRequestMessage source,
            byte[] bufferedPayload,
            KeyValuePair<string, IEnumerable<string>>[] bufferedContentHeaders)
        {
            HttpRequestMessage clone = new HttpRequestMessage(source.Method, source.RequestUri)
            {
                Version = source.Version
            };

            foreach (KeyValuePair<string, IEnumerable<string>> header in source.Headers)
            {
                if (!string.Equals(header.Key, "Authorization", StringComparison.OrdinalIgnoreCase))
                {
                    clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            foreach (KeyValuePair<string, object> prop in source.Properties)
            {
                clone.Properties[prop.Key] = prop.Value;
            }

            if (bufferedPayload != null)
            {
                ByteArrayContent content = new ByteArrayContent(bufferedPayload);
                if (bufferedContentHeaders != null)
                {
                    foreach (KeyValuePair<string, IEnumerable<string>> header in bufferedContentHeaders)
                    {
                        content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }

                clone.Content = content;
            }

            return clone;
        }

        private static string ResolveSessionIdFromContext()
        {
            HttpContext context = HttpContext.Current;
            ClaimsPrincipal principal = context != null ? context.User as ClaimsPrincipal : ClaimsPrincipal.Current;
            if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated)
            {
                return null;
            }

            Claim sessionClaim = principal.FindFirst(SecurityConstants.OwinSessionIdClaim);
            return sessionClaim != null ? sessionClaim.Value : null;
        }

        private static string ResolveCorrelationIdFromContext()
        {
            HttpContext context = HttpContext.Current;
            if (context == null)
            {
                return Guid.NewGuid().ToString("N");
            }

            object existing = context.Items[SecurityConstants.CorrelationIdHeader];
            string correlationId = existing as string;
            if (string.IsNullOrWhiteSpace(correlationId))
            {
                correlationId = Guid.NewGuid().ToString("N");
                context.Items[SecurityConstants.CorrelationIdHeader] = correlationId;
            }

            return correlationId;
        }
    }
}
