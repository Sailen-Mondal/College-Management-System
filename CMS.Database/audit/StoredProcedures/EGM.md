# CMS.Database/audit/StoredProcedures

## Overview
Implements stored procedures in the `audit` schema for audit log insertion and paginated search, DPDP Act 2023 consent and Two-Tier PII erasure processing, and executive KPI and NAAC regulatory summary reporting.

## Interface
- `[usp_AUD_AuditLog_Insert.sql:audit.usp_AUD_AuditLog_Insert]`: Params `@ModuleCode`, `@EntityName`, `@EntityId`, `@Action`, optional `@UserId`, `@UserName`, `@UserRole`, `@OldValuesJson`, `@NewValuesJson`, `@IpAddress`, `@CorrelationId`, `@CreatedAtUtc`; inserts audit row and returns `AuditLogId`, `CreatedAtUtc`.
- `[usp_AUD_AuditLog_Search.sql:audit.usp_AUD_AuditLog_Search]`: Params optional `@ModuleCode`, `@EntityName`, `@EntityId`, `@Action`, `@UserId`, `@FromUtc`, `@ToUtc`, `@PageNumber = 1`, `@PageSize = 25`, `@SearchTerm`, `@CorrelationId`; returns paged rows and `TotalCount`.
- `[usp_DPDP_Consent_List.sql:audit.usp_DPDP_Consent_List]`: Param optional `@StudentId`; lists consent records ordered by `RecordedAtUtc DESC`.
- `[usp_DPDP_Consent_Record.sql:audit.usp_DPDP_Consent_Record]`: Params optional `@StudentId`, `@SubjectName`, `@ConsentScope`, `@IsGranted`, `@IsAdultSelfConsent = 1`, optional `@GuardianName`; inserts consent row and returns `ConsentId`.
- `[usp_DPDP_Erasure_List.sql:audit.usp_DPDP_Erasure_List]`: Parameterless; lists erasure requests ordered by `CreatedAtUtc DESC`.
- `[usp_DPDP_Erasure_Process.sql:audit.usp_DPDP_Erasure_Process]`: Params `@StudentId`, `@Reason`, `@ProcessedByUserId`; executes Two-Tier DPDP PII erasure across `sis.Students` and `audit.AuditLog` and returns `ErasureRequestId` (`0` if student missing).
- `[usp_RPT_KpiSummary_Get.sql:audit.usp_RPT_KpiSummary_Get]`: Parameterless; returns single-row executive KPI counts and INR fee totals across `sis`, `adm`, `fac`, `fee`, `lib`, `ht`, and `exam`.
- `[usp_RPT_NaacProfile_Get.sql:audit.usp_RPT_NaacProfile_Get]`: Parameterless; returns active program-wise NAAC/AICTE metrics joined with `mst.Departments`.

## Invariants
- All 8 procedures enforce `SET NOCOUNT ON`; `usp_DPDP_Consent_Record` and `usp_DPDP_Erasure_Process` enforce `SET XACT_ABORT ON`.
- `usp_AUD_AuditLog_Search` clamps `@PageNumber` (`>= 1`) and `@PageSize` (`1..200`, default `25`) and uses `OPTION (RECOMPILE)`.
- `usp_DPDP_Erasure_Process` verifies student existence in `sis.Students` before opening a transaction, redacts student PII without altering statutory financial ledgers, and scrubs un-scrubbed `audit.AuditLog` rows (`EntityName = N'sis.Students'`, `IsPiiScrubbed = 0`).

## Side Effects
- `usp_AUD_AuditLog_Insert`: INSERT into `audit.AuditLog`.
- `usp_DPDP_Consent_Record`: INSERT into `audit.DpdpConsentRecords`.
- `usp_DPDP_Erasure_Process`: INSERT into `audit.DpdpErasureRequests` (`Completed`), UPDATE on `sis.Students` (PII redaction), and UPDATE on `audit.AuditLog` (`IsPiiScrubbed = 1`).
- Read-only SELECT only: `usp_AUD_AuditLog_Search`, `usp_DPDP_Consent_List`, `usp_DPDP_Erasure_List`, `usp_RPT_KpiSummary_Get`, `usp_RPT_NaacProfile_Get`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
