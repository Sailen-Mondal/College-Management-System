# Students (`CMS.Business/Students`)

## Overview
Implements Module 04 (Student Information System / SIS) business contracts and service logic (`StudentService` implementing both `IStudentService` and `IStudentEnrolmentService`), covering student directory CRUD, Aadhaar masking and SHA-256 blind indexing, APAAR/ABC validation, cross-module Student 360 aggregation, bulk semester promotion, lifecycle status updates, PDF certificate issuance, parent-ward mapping, and Excel export.

## Interface
- `[IStudentService.cs:IStudentService]`: Public service contract (`ListStudentsAsync`, `GetStudentByIdAsync`, `GetStudent360Async`, `UpsertStudentAsync`, `BulkPromoteAsync`, `UpdateStatusAsync`, `ListCertificatesAsync`, `IssueCertificatePdfAsync`, `ListParentWardsAsync`, `LinkParentWardAsync`, `ExportStudentsExcelAsync`).
- `[StudentService.cs:StudentService]`: Sealed implementation of `IStudentService` and `IStudentEnrolmentService` taking `IStudentRepository`, `IPdfDocumentRenderer`, `IExcelExporter`, and optional `ICurrentUserContext`, `IAuditService`, `IAttendanceEligibilityReader`, `IFeeDuesGateway`, `ILibraryRepository`, and `IHostelTransportRepository`. Also implements `[StudentService.cs:CreateOrGetFromAdmissionAsync]`.
- Subdirectories: None.

## Invariants
- `[StudentService.cs:StudentService]`: Throws `ArgumentNullException` if `repository`, `pdfRenderer`, or `excelExporter` is null.
- Role and IDOR scoping (enforced when `ICurrentUserContext.IsAuthenticated == true`):
  - `EnsureStaffReader` requires `SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `HOD`, `FACULTY`, `EXAM_CONTROLLER`, `ACCOUNTANT`, `LIBRARIAN`, or `WARDEN` for directory listing/export.
  - `EnsureSisAdmin` requires `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` for `UpsertStudentAsync`, `BulkPromoteAsync`, `UpdateStatusAsync`, and `LinkParentWardAsync`.
  - `ResolveSelfOrWardStudentIdAsync` restricts `STUDENT` to own `StudentId` and `PARENT` to linked ward IDs on `GetStudentByIdAsync`, `GetStudent360Async`, `ListCertificatesAsync`, and `IssueCertificatePdfAsync`; student/parent callers may only issue `"IDCard"` or `"Bonafide"` certificates (not `"Transfer"` or `"Character"`).
  - `ListParentWardsAsync` overrides `parentUserId` to `_currentUser.UserId` for `PARENT` callers without admin roles.
- Domain validation:
  - `[StudentService.cs:UpsertStudentAsync]`: Optional `ApaarAbcId` must match `^\d{12}$`; `Status` must be in `StudentConstants.LifecycleStatuses`; optional `AadhaarNumber` must contain 12 digits (masked as `"XXXX-XXXX-<last4>"` and hashed with SHA-256).
  - `[StudentService.cs:BulkPromoteAsync]`: `Decision` must be in `StudentConstants.PromotionDecisions`.
  - `[StudentService.cs:UpdateStatusAsync]`: `Status` must be in `StudentConstants.LifecycleStatuses`; throws `KeyNotFoundException` if zero rows updated.
  - `[StudentService.cs:IssueCertificatePdfAsync]`: `CertificateType` must be in `StudentConstants.CertificateTypes` and student must exist.

## Side Effects
- Database reads/writes through `IStudentRepository`, plus optional cross-module Student 360 reads via `IAttendanceEligibilityReader`, `IFeeDuesGateway`, `ILibraryRepository`, and `IHostelTransportRepository`.
- In-memory PDF rendering (`IPdfDocumentRenderer.RenderDocument`) and Excel export (`IExcelExporter.Export`).
- Audit trail writes via optional `IAuditService.WriteAsync` across student upsert, admission enrolment, bulk promotion, status change, certificate issuance, and parent-ward linking.
- SHA-256 hashing (`SHA256.HashData`) of 12-digit Aadhaar numbers during `UpsertStudentAsync`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
