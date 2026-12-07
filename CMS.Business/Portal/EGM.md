# Portal (`CMS.Business/Portal`)

## Overview
Implements Student and Parent Portal business aggregation and self-service profile update request workflows, pulling cross-module read models (student profile, parent wards, daily timetable, attendance eligibility, published exam results, hall tickets, fee demands/payments, active library loans, and published notices) and enforcing student/parent/admin scoping.

## Interface
- `[PortalService.cs:IPortalService]`: Public service contract (`GetDashboardAsync`, `ListProfileRequestsAsync`, `SubmitProfileRequestAsync`, `ReviewProfileRequestAsync`).
- `[PortalService.cs:PortalService]`: Sealed implementation of `IPortalService` taking `IPortalRepository`, `IStudentRepository`, `ITimetableRepository`, `IAttendanceEligibilityReader`, `IExamRepository`, `IFeeRepository`, `ILibraryRepository`, `INoticeRepository`, and optional `ICurrentUserContext` and `IAuditService`.
- Subdirectories: None.

## Invariants
- `[PortalService.cs:PortalService]`: Throws `ArgumentNullException` if any of the 8 required repository/reader dependencies is null.
- `[PortalService.cs:ResolvePortalStudentIdAsync]`: Authenticated `STUDENT` is locked to `ICurrentUserContext.StudentId`; authenticated `PARENT` is locked to linked ward IDs (combining `WardStudentIds` and `IStudentRepository.ListParentWardsAsync`); admin roles (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `HOD`) or unauthenticated context default `null` to `1001`; other authenticated roles throw `UnauthorizedAccessException`.
- `[PortalService.cs:ListProfileRequestsAsync]` / `[PortalService.cs:ReviewProfileRequestAsync]`: Non-admin student/parent callers see only their scoped student requests; `ReviewProfileRequestAsync` requires `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR`, accepts only `"Approved"` or `"Rejected"` (case-insensitive, normalized), and throws `InvalidOperationException` if zero rows are updated.
- `[PortalService.cs:GetDashboardAsync]`: Throws `KeyNotFoundException` if student does not exist; maps `DayOfWeek.Sunday` (`0`) to `1` for timetable lookup; skips timetable query when `SectionId` is null.

## Side Effects
- Cross-module database reads via `IStudentRepository`, `ITimetableRepository`, `IAttendanceEligibilityReader`, `IExamRepository`, `IFeeRepository`, `ILibraryRepository`, `INoticeRepository`, and `IPortalRepository`.
- Database writes via `IPortalRepository.CreateProfileRequestAsync` and `ReviewProfileRequestAsync`.
- Audit trail writes via optional `IAuditService.WriteAsync` for `SUBMIT_PROFILE_UPDATE` and `REVIEW_PROFILE_UPDATE` on `sis.ProfileUpdateRequests`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
