// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Domain exception conveying structured HTTP status codes and validation errors for Auth workflows.

namespace CMS.Business.Auth
{
    public sealed class AuthFailureException : Exception
    {
        public AuthFailureException(
            int statusCode,
            string title,
            string message,
            IReadOnlyDictionary<string, string[]>? errors = null)
            : base(message)
        {
            StatusCode = statusCode;
            Title = title;
            Errors = errors;
        }

        public int StatusCode { get; }

        public string Title { get; }

        public IReadOnlyDictionary<string, string[]>? Errors { get; }
    }
}
