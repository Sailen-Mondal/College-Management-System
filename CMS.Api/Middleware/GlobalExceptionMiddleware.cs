// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Global exception handling middleware returning RFC 7807 ProblemDetails inside ApiEnvelope<object>.

using System.Text.Json;
using CMS.Models.Common;
using FluentValidation;

namespace CMS.Api.Middleware
{
    public sealed class GlobalExceptionMiddleware
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;
        private readonly IHostEnvironment _environment;

        public GlobalExceptionMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionMiddleware> logger,
            IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(next);
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(environment);

            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            try
            {
                await _next(context).ConfigureAwait(false);
            }
            catch (Exception ex) when (!context.Response.HasStarted)
            {
                await HandleExceptionAsync(context, ex).ConfigureAwait(false);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var correlationId = context.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var item)
                ? item?.ToString()
                : context.TraceIdentifier;

            var (statusCode, title, detail, errors) = MapException(exception);

            if (statusCode >= StatusCodes.Status500InternalServerError)
            {
                _logger.LogError(exception, "Unhandled exception for {Path} (CorrelationId: {CorrelationId})", context.Request.Path, correlationId);
            }
            else
            {
                _logger.LogWarning("Request failed with {StatusCode} for {Path} (CorrelationId: {CorrelationId}): {Message}", statusCode, context.Request.Path, correlationId, exception.Message);
            }

            var problem = new ProblemDetailsDto
            {
                Type = $"https://httpstatuses.com/{statusCode}",
                Title = title,
                Status = statusCode,
                Detail = detail,
                Instance = context.Request.Path.Value,
                Errors = errors
            };

            var envelope = ApiEnvelope<object>.Fail(problem, correlationId);
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            await JsonSerializer.SerializeAsync(context.Response.Body, envelope, JsonOptions, context.RequestAborted)
                .ConfigureAwait(false);
        }

        private (int StatusCode, string Title, string? Detail, Dictionary<string, string[]> Errors) MapException(Exception exception)
        {
            var emptyErrors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

            switch (exception)
            {
                case ValidationException validationEx:
                    var validationErrors = validationEx.Errors
                        .GroupBy(e => e.PropertyName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(
                            g => g.Key,
                            g => g.Select(e => e.ErrorMessage).Distinct().ToArray(),
                            StringComparer.OrdinalIgnoreCase);
                    return (StatusCodes.Status400BadRequest, "Validation Failed", "One or more validation errors occurred.", validationErrors);

                case ArgumentException argEx:
                    return (StatusCodes.Status400BadRequest, "Invalid Request", argEx.Message, emptyErrors);

                case UnauthorizedAccessException:
                    return (StatusCodes.Status403Forbidden, "Forbidden", "You are not authorized to access this resource.", emptyErrors);

                case KeyNotFoundException keyNotFoundEx:
                    return (StatusCodes.Status404NotFound, "Resource Not Found", keyNotFoundEx.Message, emptyErrors);

                default:
                    // Never expose raw exception messages or stack traces in Production responses.
                    var detail = _environment.IsProduction()
                        ? "An unexpected error occurred. Reference the correlation ID when contacting support."
                        : exception.Message;
                    return (StatusCodes.Status500InternalServerError, "Internal Server Error", detail, emptyErrors);
            }
        }
    }
}
