# CMS.Api Security

## Overview
HTTP-backed implementation of `ICurrentUserContext` that projects authenticated JWT claims, CMS scope identifiers, correlation ID, and client IP address from `IHttpContextAccessor`.

## Interface
- `[CurrentUserContext.cs:CurrentUserContext]` - implements `ICurrentUserContext`; constructor `CurrentUserContext(IHttpContextAccessor httpContextAccessor)`.
- `[CurrentUserContext.cs:IsAuthenticated]` - `bool` indicating whether `Principal?.Identity?.IsAuthenticated == true`.
- `[CurrentUserContext.cs:UserId]` - `long?` parsed from `ClaimTypes.NameIdentifier` or `"sub"`.
- `[CurrentUserContext.cs:Username]` - `string?` read from `ClaimTypes.Name` or `"unique_name"`.
- `[CurrentUserContext.cs:RoleCodes]` - `IReadOnlyList<string>` deduplicated (`OrdinalIgnoreCase`) from `ClaimTypes.Role` and `"role"` claims.
- `[CurrentUserContext.cs:DepartmentId]` - `long?` parsed from `"cms_dept_id"`.
- `[CurrentUserContext.cs:StudentId]` - `long?` parsed from `"cms_student_id"`.
- `[CurrentUserContext.cs:FacultyId]` - `long?` parsed from `"cms_faculty_id"`.
- `[CurrentUserContext.cs:WardStudentIds]` - `IReadOnlyList<long>` parsed from all `"cms_ward_id"` claims.
- `[CurrentUserContext.cs:CorrelationId]` - `string?` from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` or `HttpContext.TraceIdentifier`.
- `[CurrentUserContext.cs:IpAddress]` - `string?` from `HttpContext.Connection.RemoteIpAddress?.ToString()`.
- `[CurrentUserContext.cs:IsInRole]` - `bool IsInRole(string roleCode)`.
- `[CurrentUserContext.cs:HasAnyRole]` - `bool HasAnyRole(params string[] roleCodes)`.

## Invariants
- Constructor guards `httpContextAccessor` with `ArgumentNullException.ThrowIfNull`.
- `RoleCodes` returns an empty array when `Principal` is null and filters out null/whitespace role claims before case-insensitive deduplication.
- `IsInRole` returns `false` on null/whitespace `roleCode` and compares with `StringComparison.OrdinalIgnoreCase`.
- `HasAnyRole` returns `false` when `roleCodes` is null or empty.
- Numeric claims (`UserId`, `DepartmentId`, `StudentId`, `FacultyId`, `WardStudentIds`) ignore unparseable claim values safely via `long.TryParse`.

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
