# CMS.DataAccess/Admissions

## Overview
Provides the ADO.NET data-access abstraction and SQL Server stored-procedure implementation for Module 03 Admissions (`adm` schema), covering admission cycles, applicant submissions, fee payment recording, document metadata attachment, scrutiny stage transitions, merit allocation, and admission analytics.

## Interface
- `[IAdmissionsRepository.cs:IAdmissionsRepository]` - Repository contract exposing `ListCyclesAsync`, `UpsertCycleAsync`, `ListApplicationsAsync`, `GetApplicationAsync`, `SubmitApplicationAsync`, `RecordPaymentAsync`, `AttachDocumentAsync`, `UpdateStageAsync`, `SaveMeritSlotAsync`, and `GetAnalyticsSummaryAsync`.
- `[SqlAdmissionsRepository.cs:SqlAdmissionsRepository]` - Sealed implementation executing `[adm].[usp_ADM_Cycle_List]`, `[adm].[usp_ADM_Cycle_Upsert]`, `[adm].[usp_ADM_Application_List]`, `[adm].[usp_ADM_Application_GetByNoOrId]`, `[adm].[usp_ADM_Application_Submit]`, `[adm].[usp_ADM_Application_RecordPayment]`, `[adm].[usp_ADM_Application_AttachDocument]`, `[adm].[usp_ADM_Application_UpdateStage]`, `[adm].[usp_ADM_MeritList_SaveSlot]`, and `[adm].[usp_ADM_Analytics_GetSummary]` via `ISqlHelper`.

## Invariants
- `SqlAdmissionsRepository` requires a non-null `ISqlHelper` instance at construction.
- `UpsertCycleAsync` and `SubmitApplicationAsync` reject null request objects via `ArgumentNullException.ThrowIfNull`.
- Date inputs (`OpenDate`, `CloseDate`, `DateOfBirth`) are truncated via `.Date` and bound as `SqlDbType.Date`.
- `SubmitApplicationAsync` returns a `SubmitApplicationResultDto` with `ResultCode = -1` if `[adm].[usp_ADM_Application_Submit]` yields no row.
- All database access is restricted to schema-qualified `[adm].[usp_ADM_*]` stored procedures.

## Side Effects
- Reads and mutates admission cycles, applications, payment references, document scan metadata, scrutiny stages, and merit list allocations in the `[adm]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
