# CMS.Database/adm/Tables

## Overview
Defines the core relational tables for the admissions (`adm`) schema, storing admission cycles with category seat quotas, online applications with merit scoring and payment tracking, uploaded applicant document metadata, and scrutiny stage transition audit logs.

## Interface
- `[AdmissionCycles.sql:adm.AdmissionCycles]`: Program admission cycle and category quota table (`CycleId` PK, `CycleCode` UQ, `AcademicYearId`, `ProgramId`, `OpenDate`, `CloseDate`, `ApplicationFeeInr`, `TotalIntake`, `GeneralSeats`, `ObcNclSeats`, `ScSeats`, `StSeats`, `EwsSeats`, `IsActive`, `UpdatedAtUtc`).
- `[ApplicationDocuments.sql:adm.ApplicationDocuments]`: Verified out-of-web-root applicant document metadata (`DocumentId` PK, `ApplicationId`, `DocumentType`, `OriginalFileName`, `StorageKey`, `ContentType`, `SizeBytes`, `Sha256Hex`, `ScanStatus`, `UploadedAtUtc`).
- `[Applications.sql:adm.Applications]`: Online admission applications with merit ranking, fee payment state, scrutiny status, and enrolment linkage (`ApplicationId` PK, `ApplicationNo` UQ, `CycleId`, `ProgramId`, `AcademicYearId`, `MeritIndexScore`, `PaymentStatus`, `ScrutinyStatus`, `MeritRank`, `EnrolledStudentId`, `EnrolmentNo`; index `IX_adm_Applications_Cycle_Status`).
- `[ApplicationStageLogs.sql:adm.ApplicationStageLogs]`: Scrutiny stage transition audit history (`LogId` PK, `ApplicationId`, `FromStatus`, `ToStatus`, `Remarks`, `ActorUserId`, `LoggedAtUtc`).

## Invariants
- `adm.AdmissionCycles` enforces `PK_adm_AdmissionCycles`, `UQ_adm_AdmissionCycles_Code`, foreign keys to `mst.AcademicYears` and `mst.Programs`, and `CK_adm_Cycles_Seats` (`TotalIntake > 0` and category seat sum `<= TotalIntake`).
- `adm.ApplicationDocuments` enforces `PK_adm_ApplicationDocuments`, FK to `adm.Applications`, `CK_adm_Docs_Type` (`Photo`, `Marksheet12th`, `IdProof`, `CategoryCert`), and `CK_adm_Docs_Scan` (`Clean`, `Rejected`).
- `adm.Applications` enforces `PK_adm_Applications`, `UQ_adm_Applications_No`, FKs to `adm.AdmissionCycles` and `mst.Programs`, `CK_adm_App_Category` (`General`, `OBC-NCL`, `SC`, `ST`, `EWS`), `CK_adm_App_Payment` (`Pending`, `Paid`), and `CK_adm_App_Scrutiny` (`Submitted`, `Verified`, `Shortlisted`, `Admitted`, `Rejected`, `Withdrawn`).
- `adm.ApplicationStageLogs` enforces `PK_adm_ApplicationStageLogs` and FK to `adm.Applications`.

## Side Effects
- Static DDL definitions creating four `[adm]` schema tables, constraints, defaults, and `IX_adm_Applications_Cycle_Status`; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
