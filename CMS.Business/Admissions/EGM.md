# Admissions (`CMS.Business/Admissions`)

## Overview
Implements Module 03 (Admissions) business services for admission cycle configuration, public application submission and tracking, quarantine disk upload with magic-byte validation, application fee payment recording, scrutiny stage transitions with automatic SIS student enrolment, Open-First quota merit list generation, and admission analytics.

## Interface
- `[IAdmissionsService.cs:IAdmissionsService]`: Public service contract (`ListCyclesAsync`, `UpsertCycleAsync`, `ListApplicationsAsync`, `TrackApplicationAsync`, `SubmitApplicationAsync`, `UploadDocumentAsync`, `RecordApplicationPaymentAsync`, `TransitionStageAsync`, `GenerateMeritListAsync`, `GetAnalyticsSummaryAsync`).
- `[AdmissionsService.cs:AdmissionsService]`: Sealed implementation of `IAdmissionsService` taking `IAdmissionsRepository`, `IFileStorageService`, `IAntivirusScanner`, `IStudentEnrolmentService`, and optional `ICurrentUserContext`, `IAuditService`, and `INotificationDispatcher`.
- `[LocalUploadServices.cs:LocalDiskFileStorageService]`: Sealed `IFileStorageService` implementation (`SaveAsync`, `OpenReadAsync`, `DeleteAsync`) storing uploaded files under `App_Data/QuarantineUploads`.
- `[LocalUploadServices.cs:MagicByteAntivirusScanner]`: Sealed `IAntivirusScanner` implementation (`ScanAsync`) validating file extensions and leading magic bytes.
- Subdirectories: None.

## Invariants
- `[AdmissionsService.cs:EnsureAdmissionsStaff]`: When `ICurrentUserContext` is authenticated, `UpsertCycleAsync`, `ListApplicationsAsync`, `TransitionStageAsync`, `GenerateMeritListAsync`, and `GetAnalyticsSummaryAsync` require `SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, or `HOD` (`UnauthorizedAccessException` otherwise).
- `[AdmissionsService.cs:UpsertCycleAsync]`: Sum of `GeneralSeats`, `ObcNclSeats`, `ScSeats`, `StSeats`, and `EwsSeats` must not exceed `TotalIntake` (`ArgumentException`).
- `[AdmissionsService.cs:TrackApplicationAsync]`: Requires non-whitespace `applicationNo` and `mobile`; normalizes `applicationNo` to trimmed uppercase and `mobile` to trimmed string; throws `KeyNotFoundException` if not found.
- `[AdmissionsService.cs:SubmitApplicationAsync]`: Validates `Category` against `AdmissionsConstants.Categories`; throws `KeyNotFoundException` if repository `ResultCode != 0`.
- `[AdmissionsService.cs:UploadDocumentAsync]`: `documentType` must match `AdmissionsConstants.DocumentTypes`; application must exist; stream length must be `1..2097152` bytes (2 MB); `IAntivirusScanner.ScanAsync` must return `IsClean == true`.
- `[AdmissionsService.cs:RecordApplicationPaymentAsync]`: Requires non-whitespace `PaymentReference`; throws `KeyNotFoundException` if zero rows are updated.
- `[AdmissionsService.cs:TransitionStageAsync]`: Validates `ToStatus` against `AdmissionsConstants.ScrutinyStages`; transitioning to `"Admitted"` requires `PaymentStatus == "Paid"` (`InvalidOperationException`) before calling `IStudentEnrolmentService.CreateOrGetFromAdmissionAsync`.
- `[AdmissionsService.cs:GenerateMeritListAsync]`: Filters eligible applicants (`PaymentStatus == "Paid"` and `ScrutinyStatus` in `{"Verified", "Shortlisted"}`), sorts by `MeritIndexScore` desc, `EntranceScore` desc, `ApplicationId` asc, and allocates `GeneralSeats` first across all categories before category buckets (`OBC-NCL`, `SC`, `ST`, `EWS`).
- `[LocalUploadServices.cs:LocalDiskFileStorageService]`: Sanitizes `moduleFolder` to alphanumeric, `-`, `_`; assigns GUID filename with lowercased extension; blocks path traversal outside `_rootDirectory` on `OpenReadAsync` and `DeleteAsync`.
- `[LocalUploadServices.cs:MagicByteAntivirusScanner]`: Accepts only `.pdf` (`25 50 44 46`), `.jpg`/`.jpeg` (`FF D8 FF`), and `.png` (`89 50 4E 47`) headers; rewinds seekable streams after inspection.

## Side Effects
- Database reads/writes through `IAdmissionsRepository` (`ListCyclesAsync`, `UpsertCycleAsync`, `ListApplicationsAsync`, `GetApplicationAsync`, `SubmitApplicationAsync`, `AttachDocumentAsync`, `RecordPaymentAsync`, `UpdateStageAsync`, `SaveMeritSlotAsync`, `GetAnalyticsSummaryAsync`).
- Cross-module SIS student provisioning via `IStudentEnrolmentService.CreateOrGetFromAdmissionAsync` when transitioning an application to `"Admitted"`.
- Disk I/O in `LocalDiskFileStorageService` creating quarantine directories, writing uploaded files, computing SHA-256 digests, opening read streams, and deleting files under `App_Data/QuarantineUploads`.
- Audit trail writes via optional `IAuditService.WriteAsync` on cycle upserts, document uploads, stage transitions, and merit list generation.
- Email outbox queueing via optional `INotificationDispatcher.EnqueueAsync` (`JobType = "ADM_STAGE_UPDATE"`, `Channel = "EMAIL"`) on application submission and stage transitions when applicant email is present.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
