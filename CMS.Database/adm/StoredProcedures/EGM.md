# CMS.Database/adm/StoredProcedures

## Overview
Implements the stored procedures for the admissions (`adm`) schema, covering admission cycle upserts and listing, online application submission with merit index calculation, document attachment, payment recording, scrutiny stage transitions, merit slot allocation, application lookup/listing, and funnel analytics.

## Interface
- `[usp_ADM_Analytics_GetSummary.sql:adm.usp_ADM_Analytics_GetSummary]`: Params `@AcademicYearId = NULL`; returns application funnel counts grouped by `CycleId`, `CycleCode`, `ProgramCode`, and `Category`.
- `[usp_ADM_Application_AttachDocument.sql:adm.usp_ADM_Application_AttachDocument]`: Params `@ApplicationId`, `@DocumentType`, `@OriginalFileName`, `@StorageKey`, `@ContentType`, `@SizeBytes`, `@Sha256Hex`, `@ScanStatus = N'Clean'`; inserts document metadata and returns `DocumentId`.
- `[usp_ADM_Application_GetByNoOrId.sql:adm.usp_ADM_Application_GetByNoOrId]`: Params `@ApplicationId = NULL`, `@ApplicationNo = NULL`, `@Mobile = NULL`; returns TOP 1 application joined with cycle and program metadata.
- `[usp_ADM_Application_List.sql:adm.usp_ADM_Application_List]`: Params `@CycleId = NULL`, `@ProgramId = NULL`, `@ScrutinyStatus = NULL`, `@Category = NULL`, `@SearchTerm = NULL`; returns filtered applications ordered by `MeritRank`, `MeritIndexScore DESC`, `SubmittedAtUtc DESC`.
- `[usp_ADM_Application_RecordPayment.sql:adm.usp_ADM_Application_RecordPayment]`: Params `@ApplicationId`, `@PaymentReference`; sets `PaymentStatus = 'Paid'` and returns `RowsAffected`.
- `[usp_ADM_Application_Submit.sql:adm.usp_ADM_Application_Submit]`: Params `@CycleId`, `@FullName`, `@DateOfBirth`, `@Gender`, `@Category`, `@IsPwD`, `@Email`, `@Mobile`, `@GuardianName`, `@GuardianMobile`, `@AddressLine`, `@City`, `@State`, `@TwelfthPercent`, `@EntranceScore`; validates active cycle, computes merit score, generates unique `ApplicationNo`, inserts application and stage log, and returns `ResultCode`, `ResultMessage`, `ApplicationId`, `ApplicationNo`.
- `[usp_ADM_Application_UpdateStage.sql:adm.usp_ADM_Application_UpdateStage]`: Params `@ApplicationId`, `@ToStatus`, `@Remarks = NULL`, `@ActorUserId = NULL`, `@EnrolledStudentId = NULL`, `@EnrolmentNo = NULL`; updates scrutiny status, optionally links enrolled student, logs stage transition, and returns `RowsAffected`.
- `[usp_ADM_Cycle_List.sql:adm.usp_ADM_Cycle_List]`: Params `@AcademicYearId = NULL`, `@ActiveOnly = 1`; lists admission cycles joined with `mst.AcademicYears` and `mst.Programs`.
- `[usp_ADM_Cycle_Upsert.sql:adm.usp_ADM_Cycle_Upsert]`: Params `@CycleId = NULL`, `@AcademicYearId`, `@ProgramId`, `@CycleCode`, `@Title`, `@OpenDate`, `@CloseDate`, `@ApplicationFeeInr = 500.00`, `@TotalIntake`, `@GeneralSeats`, `@ObcNclSeats`, `@ScSeats`, `@StSeats`, `@EwsSeats`, `@IsActive = 1`; upserts cycle and returns `CycleId`.
- `[usp_ADM_MeritList_SaveSlot.sql:adm.usp_ADM_MeritList_SaveSlot]`: Params `@ApplicationId`, `@MeritRank`, `@AllocatedCategory`, `@Shortlist = 1`, `@ActorUserId = NULL`; saves merit rank/category, optionally promotes `Submitted`/`Verified` to `Shortlisted`, logs transition, and returns `RowsAffected`.

## Invariants
- All 10 procedures enforce `SET NOCOUNT ON`; all 6 write procedures enforce `SET XACT_ABORT ON`.
- `usp_ADM_Application_Submit` rejects missing or inactive (`IsActive = 0`) cycles with `ResultCode = -1`, computes `MeritIndexScore` as `ROUND((@EntranceScore * 0.60) + (@TwelfthPercent * 0.40), 2)`, guarantees unique `ApplicationNo` (`ADM26-` prefix) via existence loop, and wraps Application and StageLog writes in `BEGIN TRAN / COMMIT TRAN`.
- `usp_ADM_Application_UpdateStage` locks the target application row with `WITH (UPDLOCK, HOLDLOCK)`, returns `0` if missing, preserves `EnrolledStudentId`/`EnrolmentNo` via `ISNULL`, and sets `RejectionReason` only when `@ToStatus = 'Rejected'`.
- `usp_ADM_MeritList_SaveSlot` promotes `ScrutinyStatus` to `'Shortlisted'` only when `@Shortlist = 1` and current status is `'Submitted'` or `'Verified'`, writing `ApplicationStageLogs` only on status change.

## Side Effects
- `usp_ADM_Analytics_GetSummary`, `usp_ADM_Application_GetByNoOrId`, `usp_ADM_Application_List`, `usp_ADM_Cycle_List`: None (read-only SELECT).
- `usp_ADM_Application_AttachDocument`: INSERT into `adm.ApplicationDocuments`.
- `usp_ADM_Application_RecordPayment`: UPDATE on `adm.Applications`.
- `usp_ADM_Application_Submit`: INSERT into `adm.Applications` and `adm.ApplicationStageLogs`.
- `usp_ADM_Application_UpdateStage`: UPDATE on `adm.Applications` and INSERT into `adm.ApplicationStageLogs`.
- `usp_ADM_Cycle_Upsert`: INSERT or UPDATE on `adm.AdmissionCycles`.
- `usp_ADM_MeritList_SaveSlot`: UPDATE on `adm.Applications` and conditional INSERT into `adm.ApplicationStageLogs`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
