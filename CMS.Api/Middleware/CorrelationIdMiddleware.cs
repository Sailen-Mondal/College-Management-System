// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Correlation ID propagation middleware attaching X-Correlation-ID to HttpContext, response headers, and Serilog context.

using System.Text.RegularExpressions;
using CMS.Models.Common;
using Serilog.Context;

namespace CMS.Api.Middleware
{
    public sealed partial class CorrelationIdMiddleware
    {
        private readonly RequestDelegate _next;

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            ArgumentNullException.ThrowIfNull(next);
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var correlationId = ResolveOrCreateCorrelationId(context);
            context.Items[SecurityConstants.CorrelationIdHeader] = correlationId;
            context.TraceIdentifier = correlationId;

            context.Response.OnStarting(() =>
            {
                context.Response.Headers[SecurityConstants.CorrelationIdHeader] = correlationId;
                return Task.CompletedTask;
            });

            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                await _next(context).ConfigureAwait(false);
            }
        }

        private static string ResolveOrCreateCorrelationId(HttpContext context)
        {
            if (context.Request.Headers.TryGetValue(SecurityConstants.CorrelationIdHeader, out var values))
            {
                var candidate = values.ToString().Trim();
                if (SafeCorrelationIdRegex().IsMatch(candidate))
                {
                    return candidate;
                }
            }

            return Guid.NewGuid().ToString("N");
        }

        // Accept bounded alphanumeric/dash/underscore IDs only to prevent log forging via header injection.
        [GeneratedRegex(@"^[A-Za-z0-9\-_]{8,64}$", RegexOptions.CultureInvariant)]
        private static partial Regex SafeCorrelationIdRegex();
    }
}
