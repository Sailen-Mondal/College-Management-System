// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Authenticated user and record-ownership context abstraction for RBAC and IDOR checks.

namespace CMS.Business.Common
{
    public interface ICurrentUserContext
    {
        bool IsAuthenticated { get; }

        long? UserId { get; }

        string? Username { get; }

        IReadOnlyList<string> RoleCodes { get; }

        long? DepartmentId { get; }

        long? StudentId { get; }

        long? FacultyId { get; }

        IReadOnlyList<long> WardStudentIds { get; }

        string? CorrelationId { get; }

        string? IpAddress { get; }

        bool IsInRole(string roleCode);

        bool HasAnyRole(params string[] roleCodes);
    }
}
