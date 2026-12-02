// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Standard API response envelope shared across CMS.Api, CMS.Business, and CMS.Web.

using System;

namespace CMS.Models.Common
{
    public class ApiEnvelope<T>
    {
        public bool Success { get; set; }

        public T? Data { get; set; }

        public ProblemDetailsDto? Error { get; set; }

        public string? CorrelationId { get; set; }

        public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;

        public static ApiEnvelope<T> Ok(T data, string? correlationId = null)
        {
            return new ApiEnvelope<T>
            {
                Success = true,
                Data = data,
                Error = null,
                CorrelationId = correlationId,
                TimestampUtc = DateTimeOffset.UtcNow
            };
        }

        public static ApiEnvelope<T> Fail(ProblemDetailsDto error, string? correlationId = null)
        {
            if (error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            return new ApiEnvelope<T>
            {
                Success = false,
                Data = default,
                Error = error,
                CorrelationId = correlationId,
                TimestampUtc = DateTimeOffset.UtcNow
            };
        }

        public static ApiEnvelope<T> Fail(
            string title,
            int status,
            string? detail = null,
            string? correlationId = null,
            string? instance = null)
        {
            return Fail(
                new ProblemDetailsDto
                {
                    Type = $"https://httpstatuses.com/{status}",
                    Title = title,
                    Status = status,
                    Detail = detail,
                    Instance = instance
                },
                correlationId);
        }
    }
}
