// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Shared BFF API client wrapper, error extraction, and OWIN cookie sign-in helper for Auth area controllers.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using CMS.Models.Auth;
using CMS.Models.Common;
using CMS.Web.Infrastructure;
using Microsoft.Owin.Security;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Auth.Models
{
    internal sealed class ApiCallResult<T>
    {
        public bool Success { get; set; }

        public HttpStatusCode StatusCode { get; set; }

        public T Data { get; set; }

        public string ErrorMessage { get; set; } = string.Empty;

        public Dictionary<string, string[]> FieldErrors { get; set; } =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
    }

    internal static class AuthBffHelper
    {
        public static async Task<ApiCallResult<T>> GetAsync<T>(string relativeUrl)
        {
            return await SendAsync<T>(HttpMethod.Get, relativeUrl, null).ConfigureAwait(false);
        }

        public static async Task<ApiCallResult<T>> PostAsync<T>(string relativeUrl, object payload)
        {
            return await SendAsync<T>(HttpMethod.Post, relativeUrl, payload).ConfigureAwait(false);
        }

        public static async Task<ApiCallResult<T>> PatchAsync<T>(string relativeUrl, object payload)
        {
            return await SendAsync<T>(new HttpMethod("PATCH"), relativeUrl, payload).ConfigureAwait(false);
        }

        public static async Task<ApiCallResult<T>> DeleteAsync<T>(string relativeUrl)
        {
            return await SendAsync<T>(HttpMethod.Delete, relativeUrl, null).ConfigureAwait(false);
        }

        public static async Task<ApiCallResult<T>> SendAsync<T>(HttpMethod method, string relativeUrl, object payload)
        {
            try
            {
                using (HttpRequestMessage request = new HttpRequestMessage(method, relativeUrl))
                {
                    if (payload != null)
                    {
                        string json = JsonConvert.SerializeObject(payload);
                        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    }

                    using (HttpResponseMessage response = await CmsApiClientFactory.Instance.SendAsync(request).ConfigureAwait(false))
                    {
                        string body = response.Content != null
                            ? await response.Content.ReadAsStringAsync().ConfigureAwait(false)
                            : string.Empty;

                        ApiEnvelope<T> envelope = TryDeserializeEnvelope<T>(body);
                        if (response.IsSuccessStatusCode && envelope != null && envelope.Success)
                        {
                            return new ApiCallResult<T>
                            {
                                Success = true,
                                StatusCode = response.StatusCode,
                                Data = envelope.Data
                            };
                        }

                        return new ApiCallResult<T>
                        {
                            Success = false,
                            StatusCode = response.StatusCode,
                            ErrorMessage = ExtractErrorMessage(envelope != null ? envelope.Error : null, response),
                            FieldErrors = envelope != null && envelope.Error != null && envelope.Error.Errors != null
                                ? envelope.Error.Errors
                                : new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                        };
                    }
                }
            }
            catch (HttpRequestException)
            {
                return new ApiCallResult<T>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.ServiceUnavailable,
                    ErrorMessage = "Authentication service (CMS.Api) is unreachable. Please check that the API server is running."
                };
            }
            catch (TaskCanceledException)
            {
                return new ApiCallResult<T>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.GatewayTimeout,
                    ErrorMessage = "Authentication service request timed out. Please try again."
                };
            }
            catch (Exception ex)
            {
                return new ApiCallResult<T>
                {
                    Success = false,
                    StatusCode = HttpStatusCode.InternalServerError,
                    ErrorMessage = "Unexpected error communicating with CMS.Api: " + ex.Message
                };
            }
        }

        public static void SignInSession(HttpContextBase httpContext, AuthSessionResponseDto sessionData)
        {
            if (httpContext == null)
            {
                throw new ArgumentNullException(nameof(httpContext));
            }

            if (sessionData == null)
            {
                throw new ArgumentNullException(nameof(sessionData));
            }

            if (string.IsNullOrWhiteSpace(sessionData.SessionId) || string.IsNullOrWhiteSpace(sessionData.AccessToken))
            {
                throw new InvalidOperationException("Cannot establish OWIN session without SessionId and AccessToken.");
            }

            TokenSessionEntry vaultEntry = new TokenSessionEntry
            {
                SessionId = sessionData.SessionId,
                AccessToken = sessionData.AccessToken,
                RefreshToken = sessionData.RefreshToken ?? string.Empty,
                AccessTokenExpiresAtUtc = sessionData.AccessTokenExpiresAtUtc,
                RefreshTokenExpiresAtUtc = sessionData.RefreshTokenExpiresAtUtc
            };
            InMemoryTokenVault.Shared.Store(vaultEntry);

            string displayName = !string.IsNullOrWhiteSpace(sessionData.FullName)
                ? sessionData.FullName
                : sessionData.Username;

            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, sessionData.UserId.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Name, displayName ?? string.Empty),
                new Claim("cms_username", sessionData.Username ?? string.Empty),
                new Claim(SecurityConstants.OwinSessionIdClaim, sessionData.SessionId)
            };

            if (sessionData.RequiresPasswordChange)
            {
                claims.Add(new Claim("cms_must_change_pwd", "true"));
            }

            if (sessionData.RoleCodes != null)
            {
                foreach (string roleCode in sessionData.RoleCodes)
                {
                    if (!string.IsNullOrWhiteSpace(roleCode))
                    {
                        claims.Add(new Claim(ClaimTypes.Role, roleCode.Trim()));
                    }
                }
            }

            ClaimsIdentity identity = new ClaimsIdentity(claims, Startup.CookieAuthenticationType);
            AuthenticationProperties props = new AuthenticationProperties
            {
                IsPersistent = false,
                AllowRefresh = true,
                ExpiresUtc = sessionData.RefreshTokenExpiresAtUtc > DateTimeOffset.UtcNow
                    ? sessionData.RefreshTokenExpiresAtUtc
                    : DateTimeOffset.UtcNow.AddMinutes(30)
            };

            IAuthenticationManager authManager = httpContext.GetOwinContext().Authentication;
            authManager.SignOut(Startup.CookieAuthenticationType);
            authManager.SignIn(props, identity);
        }

        public static void ClearMustChangePasswordClaim(HttpContextBase httpContext)
        {
            if (httpContext == null || httpContext.User == null)
            {
                return;
            }

            ClaimsIdentity existing = httpContext.User.Identity as ClaimsIdentity;
            if (existing == null || !existing.IsAuthenticated)
            {
                return;
            }

            List<Claim> remaining = new List<Claim>();
            foreach (Claim claim in existing.Claims)
            {
                if (!string.Equals(claim.Type, "cms_must_change_pwd", StringComparison.OrdinalIgnoreCase))
                {
                    remaining.Add(claim);
                }
            }

            ClaimsIdentity updated = new ClaimsIdentity(remaining, Startup.CookieAuthenticationType);
            IAuthenticationManager authManager = httpContext.GetOwinContext().Authentication;
            authManager.SignIn(new AuthenticationProperties { IsPersistent = false, AllowRefresh = true }, updated);
        }

        public static string GetCurrentSessionId(ClaimsPrincipal principal)
        {
            if (principal == null)
            {
                return null;
            }

            Claim claim = principal.FindFirst(SecurityConstants.OwinSessionIdClaim);
            return claim != null ? claim.Value : null;
        }

        public static void ApplyErrorsToModelState<T>(ModelStateDictionary modelState, ApiCallResult<T> result)
        {
            if (modelState == null || result == null)
            {
                return;
            }

            bool addedFieldError = false;
            if (result.FieldErrors != null)
            {
                foreach (KeyValuePair<string, string[]> kvp in result.FieldErrors)
                {
                    if (kvp.Value == null)
                    {
                        continue;
                    }

                    foreach (string msg in kvp.Value)
                    {
                        if (!string.IsNullOrWhiteSpace(msg))
                        {
                            modelState.AddModelError(kvp.Key ?? string.Empty, msg);
                            addedFieldError = true;
                        }
                    }
                }
            }

            if (!addedFieldError && !string.IsNullOrWhiteSpace(result.ErrorMessage))
            {
                modelState.AddModelError(string.Empty, result.ErrorMessage);
            }
        }

        public static async Task<IEnumerable<MenuItemDto>> TryLoadSidebarMenuAsync()
        {
            try
            {
                ApiCallResult<List<MenuItemDto>> result = await GetAsync<List<MenuItemDto>>("api/v1/auth/me/menu").ConfigureAwait(false);
                if (result.Success && result.Data != null)
                {
                    return result.Data;
                }
            }
            catch
            {
                // Sidebar falls back cleanly to defaultModules if API menu lookup fails.
            }

            return null;
        }

        private static ApiEnvelope<T> TryDeserializeEnvelope<T>(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonConvert.DeserializeObject<ApiEnvelope<T>>(body);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string ExtractErrorMessage(ProblemDetailsDto error, HttpResponseMessage response)
        {
            if (error != null)
            {
                if (error.Errors != null && error.Errors.Count > 0)
                {
                    List<string> validationMessages = new List<string>();
                    foreach (KeyValuePair<string, string[]> entry in error.Errors)
                    {
                        if (entry.Value != null)
                        {
                            foreach (string msg in entry.Value)
                            {
                                if (!string.IsNullOrWhiteSpace(msg))
                                {
                                    validationMessages.Add(msg);
                                }
                            }
                        }
                    }

                    if (validationMessages.Count > 0)
                    {
                        return string.Join(" ", validationMessages);
                    }
                }

                if (!string.IsNullOrWhiteSpace(error.Detail))
                {
                    return error.Detail;
                }

                if (!string.IsNullOrWhiteSpace(error.Title))
                {
                    return error.Title;
                }
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "API request failed with status {0} ({1}).",
                (int)response.StatusCode,
                response.ReasonPhrase);
        }
    }
}
