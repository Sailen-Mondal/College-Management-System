# CMS.Database/fac/StoredProcedures

## Overview
Implements 20 stored procedures in the `fac` schema for faculty profile CRUD, subject allocation and weekly workload reporting, leave types/balances/request workflows, monthly payroll summaries, and anonymous student feedback submission and reporting.

## Interface
- `[usp_FAC_FacultyProfile_GetById.sql:fac.usp_FAC_FacultyProfile_GetById]`, `[usp_FAC_FacultyProfile_List.sql:fac.usp_FAC_FacultyProfile_List]`, `[usp_FAC_FacultyProfile_Upsert.sql:fac.usp_FAC_FacultyProfile_Upsert]`: Faculty profile lookup, filtered search, and upsert.
- `[usp_FAC_SubjectAllocation_List.sql:fac.usp_FAC_SubjectAllocation_List]`, `[usp_FAC_SubjectAllocation_Upsert.sql:fac.usp_FAC_SubjectAllocation_Upsert]`, `[usp_FAC_SubjectAllocation_Deactivate.sql:fac.usp_FAC_SubjectAllocation_Deactivate]`, `[usp_FAC_Workload_Report.sql:fac.usp_FAC_Workload_Report]`: Teaching allocation management and theory/lab workload utilization reporting.
- `[usp_FAC_LeaveType_List.sql:fac.usp_FAC_LeaveType_List]`, `[usp_FAC_LeaveType_Upsert.sql:fac.usp_FAC_LeaveType_Upsert]`: Leave type configuration.
- `[usp_FAC_LeaveBalance_InitializeForFaculty.sql:fac.usp_FAC_LeaveBalance_InitializeForFaculty]`, `[usp_FAC_LeaveBalance_ListByFaculty.sql:fac.usp_FAC_LeaveBalance_ListByFaculty]`, `[usp_FAC_LeaveBalance_Upsert.sql:fac.usp_FAC_LeaveBalance_Upsert]`: Leave balance initialization, listing, and quota upserts.
- `[usp_FAC_LeaveRequest_Apply.sql:fac.usp_FAC_LeaveRequest_Apply]`, `[usp_FAC_LeaveRequest_GetById.sql:fac.usp_FAC_LeaveRequest_GetById]`, `[usp_FAC_LeaveRequest_List.sql:fac.usp_FAC_LeaveRequest_List]`, `[usp_FAC_LeaveRequest_Review.sql:fac.usp_FAC_LeaveRequest_Review]`: Leave application with overlap/balance reservation and state-machine review reconciliation.
- `[usp_FAC_PayrollSummary_Monthly.sql:fac.usp_FAC_PayrollSummary_Monthly]`: Monthly working-day and paid/unpaid/pending leave payable-days calculation.
- `[usp_FAC_Feedback_Submit.sql:fac.usp_FAC_Feedback_Submit]`, `[usp_FAC_Feedback_GetSummary.sql:fac.usp_FAC_Feedback_GetSummary]`, `[usp_FAC_Feedback_ListComments.sql:fac.usp_FAC_Feedback_ListComments]`: Anonymous student feedback submission and aggregated reporting.

## Invariants
- All 20 procedures enforce `SET NOCOUNT ON`; all 9 mutating procedures enforce `SET XACT_ABORT ON`.
- `usp_FAC_SubjectAllocation_Upsert` validates Active faculty (`50011`), active course (`50012`), active section matching `@AcademicYearId` (`50013`), and blocks duplicate active `Primary` allocation (`50014`).
- `usp_FAC_LeaveRequest_Apply` and `usp_FAC_LeaveRequest_Review` execute under `BEGIN TRAN` with `UPDLOCK, HOLDLOCK`, enforcing valid dates/quotas/substitutes/overlaps (`50020..50029`) and atomic `PendingDays`/`UsedDays` reconciliation.
- `usp_FAC_Feedback_Submit` requires active `fac.SubjectAllocations` (`50031`) and rejects duplicate `SubmissionHash` (`50032`); `usp_FAC_Feedback_ListComments` never exposes student identifiers.
- `usp_FAC_PayrollSummary_Monthly` counts non-Sunday active holidays using a `DATEFIRST`-independent Sunday anchor (`19000107`) with `OPTION (MAXRECURSION 64)`.

## Side Effects
- Mutates `fac.FacultyProfiles`, `fac.SubjectAllocations`, `fac.LeaveTypes`, `fac.LeaveBalances`, `fac.FacultyLeaveRequests`, and `fac.FacultyFeedback` in the respective write procedures.
- Read-only SELECT only: `usp_FAC_FacultyProfile_GetById`, `usp_FAC_FacultyProfile_List`, `usp_FAC_Feedback_GetSummary`, `usp_FAC_Feedback_ListComments`, `usp_FAC_LeaveBalance_ListByFaculty`, `usp_FAC_LeaveRequest_GetById`, `usp_FAC_LeaveRequest_List`, `usp_FAC_LeaveType_List`, `usp_FAC_PayrollSummary_Monthly`, `usp_FAC_SubjectAllocation_List`, `usp_FAC_Workload_Report`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
