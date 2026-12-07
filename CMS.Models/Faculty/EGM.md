# CMS.Models.Faculty

## Overview
Defines dependency-free DTOs, request contracts, and static domain constants for Module 05 Faculty and Staff (`FR-FAC-01..06`), covering faculty directory and profiles, subject allocations, leave types/balances/requests, workload utilization, monthly payroll summaries, and student feedback.

## Interface
- `[FacultyDtos.cs:FacultyEntityConstants]`: Static string arrays `EmploymentTypes`, `EmploymentStatuses`, `AllocationRoles`, `LeaveStatuses`, `WorkloadStatuses`, and `Genders`.
- `[FacultyDtos.cs:FacultyDirectoryItemDto]`, `[FacultyDtos.cs:FacultyProfileDto]`, and `[FacultyDtos.cs:UpsertFacultyProfileRequest]`: Faculty directory and profile management contracts (defaults: `Designation = "Assistant Professor"`, `EmploymentType = "Permanent"`, `MaxWeeklyHours = 18`, `EmploymentStatus = "Active"`).
- `[FacultyDtos.cs:SubjectAllocationDto]`, `[FacultyDtos.cs:UpsertSubjectAllocationRequest]`, and `[FacultyDtos.cs:UpdateAllocationStatusRequest]`: Faculty-course-section allocation contracts with `AllowOverload` flag.
- `[FacultyDtos.cs:LeaveTypeDto]`, `UpsertLeaveTypeRequest`, `LeaveBalanceDto`, `UpsertLeaveBalanceRequest`, `FacultyLeaveRequestDto`, `ApplyFacultyLeaveRequest`, `ReviewFacultyLeaveRequest`: Leave configuration, balances, application, and HOD/Principal approval contracts.
- `[FacultyDtos.cs:FacultyWorkloadItemDto]` and `[FacultyDtos.cs:FacultyPayrollMonthlyDto]`: Weekly workload utilization and monthly payroll/payable-days summary contracts.
- `[FacultyDtos.cs:SubmitFacultyFeedbackRequest]`, `[FacultyDtos.cs:FacultyFeedbackSummaryDto]`, and `[FacultyDtos.cs:FacultyFeedbackCommentDto]`: Course-level faculty feedback submission and aggregated rating contracts.

## Invariants
- None (pure dependency-free POCOs and static constant arrays; no data annotations or runtime validation logic).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
