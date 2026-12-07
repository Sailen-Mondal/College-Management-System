# Faculty Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 05 Faculty and Staff Management, exposing directory listings, faculty profiles, subject allocations, leave types/balances/applications/reviews/cancellations, workload reports, monthly payroll summaries and Excel exports, and student feedback submission and reporting.

## Interface
- `[FacultyController.cs:FacultyController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/faculty")]`; constructor `FacultyController(IFacultyService service, IServiceProvider serviceProvider)`.
- `[FacultyController.cs:ListDirectory]` - `[HttpGet("directory")]`; lists faculty directory items.
- `[FacultyController.cs:ListProfiles]` - `[HttpGet("profiles")]`, `[Authorize(Policy = "RequireFacultyStaffRead")]`; lists faculty profiles.
- `[FacultyController.cs:GetProfile]` - `[HttpGet("profiles/{facultyId:long}")]`, `[Authorize(Policy = "RequireFacultyStaffRead")]`; retrieves a faculty profile.
- `[FacultyController.cs:UpsertProfile]` - `[HttpPost("profiles")]`, `[Authorize(Policy = "RequireAdminStaff")]`; creates or updates a faculty profile.
- `[FacultyController.cs:ListAllocations]` - `[HttpGet("allocations")]`; lists subject allocations.
- `[FacultyController.cs:UpsertAllocation]` - `[HttpPost("allocations")]`, `[Authorize(Policy = "RequireHodOrAdmin")]`; creates or updates a subject allocation.
- `[FacultyController.cs:UpdateAllocationStatus]` - `[HttpPatch("allocations/{allocationId:long}/status")]`, `[Authorize(Policy = "RequireHodOrAdmin")]`; updates allocation active status.
- `[FacultyController.cs:ListLeaveTypes]` - `[HttpGet("leave-types")]`; lists leave types.
- `[FacultyController.cs:UpsertLeaveType]` - `[HttpPost("leave-types")]`, `[Authorize(Policy = "RequireAdminStaff")]`; creates or updates a leave type.
- `[FacultyController.cs:ListLeaveBalances]` - `[HttpGet("leave-balances")]`, `[Authorize(Policy = "RequireLeaveApplicant")]`; lists leave balances.
- `[FacultyController.cs:UpsertLeaveBalance]` - `[HttpPost("leave-balances")]`, `[Authorize(Policy = "RequireAdminStaff")]`; creates or updates a leave balance.
- `[FacultyController.cs:ListLeaveRequests]` - `[HttpGet("leaves")]`, `[Authorize(Policy = "RequireLeaveApplicant")]`; lists leave requests.
- `[FacultyController.cs:ApplyLeave]` - `[HttpPost("leaves")]`, `[Authorize(Policy = "RequireLeaveApplicant")]`; submits a faculty leave request.
- `[FacultyController.cs:ReviewLeave]` - `[HttpPatch("leaves/{leaveRequestId:long}/review")]`, `[Authorize(Policy = "RequireLeaveApprover")]`; approves or rejects a leave request.
- `[FacultyController.cs:CancelLeave]` - `[HttpPost("leaves/{leaveRequestId:long}/cancel")]`, `[Authorize(Policy = "RequireLeaveApplicant")]`; cancels a leave request.
- `[FacultyController.cs:GetWorkloadReport]` - `[HttpGet("workload")]`, `[Authorize(Policy = "RequireLeaveApplicant")]`; returns faculty workload report.
- `[FacultyController.cs:GetMonthlyPayrollSummary]` - `[HttpGet("payroll/summary")]`, `[Authorize(Policy = "RequirePayrollAccess")]`; returns monthly payroll summary.
- `[FacultyController.cs:ExportMonthlyPayroll]` - `[HttpGet("payroll/export")]`, `[Authorize(Policy = "RequirePayrollAccess")]`; exports monthly payroll as `.xlsx`.
- `[FacultyController.cs:SubmitFeedback]` - `[HttpPost("feedback")]`, `[Authorize(Policy = "RequireStudentFeedbackSubmit")]`; submits student feedback for faculty.
- `[FacultyController.cs:GetFeedbackSummary]` - `[HttpGet("feedback/summary")]`, `[Authorize(Policy = "RequireFeedbackSummaryAccess")]`; returns aggregated feedback summary.
- `[FacultyController.cs:ListFeedbackComments]` - `[HttpGet("feedback/{facultyId:long}/comments")]`, `[Authorize(Policy = "RequireFeedbackSummaryAccess")]`; lists feedback comments for a faculty member.
- `[FacultyValidators.cs:UpsertFacultyProfileValidator]` - `AbstractValidator<UpsertFacultyProfileRequest>`.
- `[FacultyValidators.cs:UpsertSubjectAllocationValidator]` - `AbstractValidator<UpsertSubjectAllocationRequest>`.
- `[FacultyValidators.cs:UpsertLeaveTypeValidator]` - `AbstractValidator<UpsertLeaveTypeRequest>`.
- `[FacultyValidators.cs:UpsertLeaveBalanceValidator]` - `AbstractValidator<UpsertLeaveBalanceRequest>`.
- `[FacultyValidators.cs:ApplyFacultyLeaveValidator]` - `AbstractValidator<ApplyFacultyLeaveRequest>`.
- `[FacultyValidators.cs:ReviewFacultyLeaveValidator]` - `AbstractValidator<ReviewFacultyLeaveRequest>`.
- `[FacultyValidators.cs:SubmitFacultyFeedbackValidator]` - `AbstractValidator<SubmitFacultyFeedbackRequest>`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` applies to all endpoints, paired with fine-grained policies (`RequireFacultyStaffRead`, `RequireAdminStaff`, `RequireHodOrAdmin`, `RequireLeaveApplicant`, `RequireLeaveApprover`, `RequirePayrollAccess`, `RequireStudentFeedbackSubmit`, `RequireFeedbackSummaryAccess`).
- `ValidateAsync<T>` resolves optional `IValidator<T>` from `IServiceProvider` and runs `ValidateAndThrowAsync` on `UpsertProfile`, `UpsertAllocation`, `UpsertLeaveType`, `UpsertLeaveBalance`, `ApplyLeave`, `ReviewLeave`, and `SubmitFeedback` (not invoked on `UpdateAllocationStatus` or `CancelLeave`).
- `CancelLeave` hardcodes `NewStatus = "Cancelled"` and forwards `request?.ReviewerRemarks` to `ReviewLeaveAsync`.
- `UpsertProfile`, `UpsertAllocation`, `UpsertLeaveType`, `UpsertLeaveBalance`, `ApplyLeave`, `ReviewLeave`, `CancelLeave`, and `SubmitFeedback` catch `InvalidOperationException` and return HTTP 409 Conflict via `ApiEnvelope<T>.Fail`.
- `ExportMonthlyPayroll` returns `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` with filename `cms-faculty-payroll-{year:0000}-{month:00}.xlsx`.
- `FacultyValidators` enforce domain constants (`FacultyEntityConstants.EmploymentTypes`, `FacultyEntityConstants.EmploymentStatuses`, `FacultyEntityConstants.AllocationRoles`), half-day leave date equality (`ToDate.Date == FromDate.Date`), review statuses `{"HodApproved", "Approved", "Rejected", "Cancelled"}`, and rating bounds 1..5.

## Side Effects
- Delegates all faculty directory, profile, allocation, leave workflow, workload, payroll summary/export, and feedback operations to `IFacultyService`.
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
