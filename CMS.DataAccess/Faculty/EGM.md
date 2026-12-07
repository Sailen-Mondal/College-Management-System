# CMS.DataAccess/Faculty

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 05 Faculty & Staff (`fac` schema), covering faculty profiles, subject allocations, leave types/balances/requests, workload and monthly payroll summaries, and anonymous student feedback.

## Interface
- `[IFacultyRepository.cs:IFacultyRepository]` - Repository contract exposing `ListProfilesAsync`, `GetProfileByIdAsync`, `UpsertProfileAsync`, `ListSubjectAllocationsAsync`, `UpsertSubjectAllocationAsync`, `UpdateSubjectAllocationStatusAsync`, `ListLeaveTypesAsync`, `UpsertLeaveTypeAsync`, `ListLeaveBalancesAsync`, `UpsertLeaveBalanceAsync`, `InitializeLeaveBalancesForFacultyAsync`, `ListLeaveRequestsAsync`, `GetLeaveRequestByIdAsync`, `ApplyLeaveRequestAsync`, `ReviewLeaveRequestAsync`, `GetWorkloadReportAsync`, `GetMonthlyPayrollSummaryAsync`, `SubmitFeedbackAsync`, `GetFeedbackSummaryAsync`, and `ListFeedbackCommentsAsync`.
- `[SqlFacultyRepository.cs:SqlFacultyRepository]` - Sealed implementation executing `fac.usp_FAC_FacultyProfile_List`, `fac.usp_FAC_FacultyProfile_GetById`, `fac.usp_FAC_FacultyProfile_Upsert`, `fac.usp_FAC_SubjectAllocation_List`, `fac.usp_FAC_SubjectAllocation_Upsert`, `fac.usp_FAC_SubjectAllocation_Deactivate`, `fac.usp_FAC_LeaveType_List`, `fac.usp_FAC_LeaveType_Upsert`, `fac.usp_FAC_LeaveBalance_ListByFaculty`, `fac.usp_FAC_LeaveBalance_Upsert`, `fac.usp_FAC_LeaveBalance_InitializeForFaculty`, `fac.usp_FAC_LeaveRequest_List`, `fac.usp_FAC_LeaveRequest_GetById`, `fac.usp_FAC_LeaveRequest_Apply`, `fac.usp_FAC_LeaveRequest_Review`, `fac.usp_FAC_Workload_Report`, `fac.usp_FAC_PayrollSummary_Monthly`, `fac.usp_FAC_Feedback_Submit`, `fac.usp_FAC_Feedback_GetSummary`, and `fac.usp_FAC_Feedback_ListComments` via `ISqlHelper`.

## Invariants
- `SqlFacultyRepository` requires a non-null `ISqlHelper` instance at construction.
- `TranslateSqlException` translates SQL error `50029` -> `KeyNotFoundException`, `{50001, 50011, 50012, 50013, 50020, 50021, 50022, 50027, 50031}` -> `ArgumentException`, and `50000..50099` or duplicate-key errors `2601`/`2627` -> `InvalidOperationException`.
- `SubmitFeedbackAsync` checked-casts rating values to `byte` (`SqlDbType.TinyInt`).
- `MapLeaveRequest` checks `HasColumn(reader, "FacultyEmail")` before reading the optional `FacultyEmail` column.

## Side Effects
- Reads and mutates faculty profiles, subject allocations, leave balances, leave workflow states, and feedback entries in the `[fac]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
