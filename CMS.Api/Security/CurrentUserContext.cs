// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: HTTP-backed implementation of ICurrentUserContext reading authenticated claims and correlation metadata.

using System.Security.Claims;
using CMS.Business.Common;
using CMS.Models.Common;

namespace CMS.Api.Security
{
    public sealed class CurrentUserContext : ICurrentUserContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
        {
            ArgumentNullException.ThrowIfNull(httpContextAccessor);
            _httpContextAccessor = httpContextAccessor;
        }

        private HttpContext? HttpContext => _httpContextAccessor.HttpContext;

        private ClaimsPrincipal? Principal => HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public long? UserId => ParseInt64Claim(ClaimTypes.NameIdentifier) ?? ParseInt64Claim("sub");

        public string? Username => Principal?.FindFirstValue(ClaimTypes.Name) ?? Principal?.FindFirstValue("unique_name");

        public IReadOnlyList<string> RoleCodes
        {
            get
            {
                if (Principal is null)
                {
                    return Array.Empty<string>();
                }

                return Principal.FindAll(ClaimTypes.Role)
                    .Concat(Principal.FindAll("role"))
                    .Select(c => c.Value)
                    .Where(v => !string.IsNullOrWhiteSpace(v))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
        }

        public long? DepartmentId => ParseInt64Claim("cms_dept_id");

        public long? StudentId => ParseInt64Claim("cms_student_id");

        public long? FacultyId => ParseInt64Claim("cms_faculty_id");

        public IReadOnlyList<long> WardStudentIds
        {
            get
            {
                if (Principal is null)
                {
                    return Array.Empty<long>();
                }

                var results = new List<long>();
                foreach (var claim in Principal.FindAll("cms_ward_id"))
                {
                    if (long.TryParse(claim.Value, out var wardId))
                    {
                        results.Add(wardId);
                    }
                }

                return results;
            }
        }

        public string? CorrelationId =>
            HttpContext is not null && HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString()
                : HttpContext?.TraceIdentifier;

        public string? IpAddress => HttpContext?.Connection.RemoteIpAddress?.ToString();

        public bool IsInRole(string roleCode)
        {
            if (string.IsNullOrWhiteSpace(roleCode))
            {
                return false;
            }

            return RoleCodes.Contains(roleCode, StringComparer.OrdinalIgnoreCase);
        }

        public bool HasAnyRole(params string[] roleCodes)
        {
            if (roleCodes is null || roleCodes.Length == 0)
            {
                return false;
            }

            return roleCodes.Any(IsInRole);
        }

        private long? ParseInt64Claim(string claimType)
        {
            var raw = Principal?.FindFirstValue(claimType);
            return long.TryParse(raw, out var value) ? value : null;
        }
    }
}
