// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: RFC 7807 ProblemDetails transfer object for consistent API validation and error payloads.

using System;
using System.Collections.Generic;

namespace CMS.Models.Common
{
    public class ProblemDetailsDto
    {
        private Dictionary<string, string[]> _errors =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        public string Type { get; set; } = "about:blank";

        public string Title { get; set; } = string.Empty;

        public int Status { get; set; }

        public string? Detail { get; set; }

        public string? Instance { get; set; }

        public Dictionary<string, string[]> Errors
        {
            get => _errors;
            set => _errors = value == null
                ? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string[]>(value, StringComparer.OrdinalIgnoreCase);
        }
    }
}
