# Faculty (`CMS.Business/Faculty`)

## Overview
Implements Module 05 (Faculty and Staff Management, `FR-FAC-01..06`) business contracts and service logic covering faculty directory queries, faculty profile management, subject allocations with active-status and weekly workload cap validation, leave type/balance/application/approval workflows, monthly payroll summaries with Excel export, and anonymous SHA-256 deduplicated student feedback.

## Interface
- `[IFacultyService.cs:IFacultyService]`: Public service contract with 20 async methods (`ListDirectoryAsync`, `ListProfilesAsync`, `GetProfileAsync`, `UpsertProfileAsync`, `ListSubjectAllocationsAsync`, `UpsertSubjectAllocationAsync`, `UpdateSubjectAllocationStatusAsync`, `ListLeaveTypesAsync`, `UpsertLeaveTypeAsync`, `ListLeaveBalancesAsync`, `UpsertLeaveBalanceAsync`, `ListLeaveRequestsAsync`, `ApplyLeaveAsync`, `ReviewLeaveAsync`, `GetWorkloadReportAsync`, `GetMonthlyPayrollSummaryAsync`, `ExportMonthlyPayrollExcelAsync`, `SubmitFeedbackAsync`, `GetFeedbackSummaryAsync`, `ListFeedbackCommentsAsync`).
- `[FacultyService.cs:FacultyService]`: Sealed implementation of `IFacultyService` taking `IFacultyRepository`, `IExcelExporter`, and optional `ICurrentUserContext`, `IAuditService`, and `INotificationDispatcher`.
- Subdirectories: None.

## Invariants
- `[FacultyService.cs:FacultyService]`: Throws `ArgumentNullException` if `repository` or `excelExporter` is null.
- Role and IDOR scoping (enforced when `ICurrentUserContext.IsAuthenticated == true`):
  - Admin/payroll roles (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `ACCOUNTANT`) hold broad read access; `HOD` callers are restricted to their `DepartmentId`; `FACULTY` callers are restricted to their own `FacultyId` across profiles, allocations, leave balances/requests, workload, and feedback comments.
  - `[FacultyService.cs:ApplyLeaveAsync]`: Non-admin authenticated callers must be `FACULTY` or `HOD` and may only apply for their own resolved `FacultyId`.
  - `[FacultyService.cs:ReviewLeaveAsync]`: Approving/rejecting requires `SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, or `HOD`, blocks non-admins from reviewing their own leave, and prevents non-admin owners from cancelling already `"Approved"` leaves.
  - `[FacultyService.cs:SubmitFeedbackAsync]`: Authenticated callers must hold `STUDENT` role (`UnauthorizedAccessException`).
- Domain validation:
  - `[FacultyService.cs:UpsertProfileAsync]`: Validates employment type/status enums, `ExperienceYears` (`0..70`), `MaxWeeklyHours` (`0..60`), `DateOfBirth < DateOfJoining`, and normalizes `EmployeeCode` (uppercase) and `Email` (lowercase).
  - `[FacultyService.cs:UpsertSubjectAllocationAsync]`: Requires `"Active"` faculty profile, `WeeklyHours` in `(0, 40]`, `SemesterNumber` in `1..12`, and enforces `activeHours + WeeklyHours <= MaxWeeklyHours` unless `AllowOverload` is true or `MaxWeeklyHours <= 0`.
  - `[FacultyService.cs:ApplyLeaveAsync]`: Validates date ordering, single-day requirement for `IsHalfDay` (`0.5m` days), `SubstituteFacultyId != FacultyId`, and sufficient `RemainingDays` in leave balances.
  - `[FacultyService.cs:GetMonthlyPayrollSummaryAsync]` / `[FacultyService.cs:ExportMonthlyPayrollExcelAsync]`: Enforce `2000 <= year <= 2100` and `1 <= month <= 12`.
  - `[FacultyService.cs:SubmitFeedbackAsync]`: Requires all four rating metrics in `1..5` and computes SHA-256 submission hash per `(actorKey, FacultyId, CourseId, AcademicYearId, SemesterNumber)`.

## Side Effects
- Database reads/writes via `IFacultyRepository`, including automatic `InitializeLeaveBalancesForFacultyAsync` when creating a new faculty profile.
- In-memory Excel export via `IExcelExporter.Export` in `ExportMonthlyPayrollExcelAsync`.
- Audit trail writes via optional `IAuditService.WriteAsync` across profile, allocation, leave type/balance/request, and payroll export actions.
- Email outbox queueing via optional `INotificationDispatcher.EnqueueAsync` (`JobType = "FACULTY_LEAVE_DECISION"`, `Channel = "EMAIL"`) on leave `"Approved"`/`"Rejected"` decisions when faculty email is present.
- In-place trimming/normalization of input strings and `FacultyId` resolution on passed request DTOs.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
