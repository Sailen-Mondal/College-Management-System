# Common (`CMS.Business/Common`)

## Overview
Provides shared cross-cutting contracts, request/result DTOs, cross-module service boundaries (Admissions to SIS; Exams/Library/HostelTransport to Fees), and core DI registration (`AddCmsBusinessCore`) used across `CMS.Business` modules.

## Interface
- `[BusinessServiceCollectionExtensions.cs:BusinessServiceCollectionExtensions]`: Static DI helper exposing `AddCmsBusinessCore(this IServiceCollection services)`.
- `[CrossModuleContracts.cs:IStudentEnrolmentService]`: Contract exposing `CreateOrGetFromAdmissionAsync`.
- `[CrossModuleContracts.cs:IFeeDuesGateway]`: Contract exposing `CheckStudentEligibilityAsync`.
- `[CrossModuleContracts.cs:IFeeDemandIssuer]`: Contract exposing `CreateDemandFromServiceAsync`.
- `[IAntivirusScanner.cs:AntivirusScanResult]` & `[IAntivirusScanner.cs:IAntivirusScanner]`: File scan result model and `ScanAsync` contract.
- `[IAuditService.cs:AuditLogWriteRequest]` & `[IAuditService.cs:IAuditService]`: Audit log payload and `WriteAsync` contract.
- `[ICurrentUserContext.cs:ICurrentUserContext]`: Authenticated caller identity, role, department/student/faculty/ward scoping, correlation, and IP context (`IsAuthenticated`, `UserId`, `Username`, `RoleCodes`, `DepartmentId`, `StudentId`, `FacultyId`, `WardStudentIds`, `CorrelationId`, `IpAddress`, `IsInRole`, `HasAnyRole`).
- `[IExcelExporter.cs:ExcelExportRequest]` & `[IExcelExporter.cs:IExcelExporter]`: Tabular export payload and `Export` / `SanitizeCellText` contract.
- `[IFileStorageService.cs:StoredFileMetadata]` & `[IFileStorageService.cs:IFileStorageService]`: File metadata and `SaveAsync` / `OpenReadAsync` / `DeleteAsync` contract.
- `[INotificationDispatcher.cs:NotificationDispatchRequest]` & `[INotificationDispatcher.cs:INotificationDispatcher]`: Outbox dispatch request and `EnqueueAsync` contract.
- `[IPdfDocumentRenderer.cs:PdfDocumentRequest]` & `[IPdfDocumentRenderer.cs:IPdfDocumentRenderer]`: Structured PDF document payload and `RenderDocument` contract.
- Subdirectories: None.

## Invariants
- `[BusinessServiceCollectionExtensions.cs:AddCmsBusinessCore]`: Throws `ArgumentNullException` if `services` is null.
- All other types in this directory are pure contracts and DTOs with safe default property initializers and no embedded validation or authorization state.

## Side Effects
- `[BusinessServiceCollectionExtensions.cs:AddCmsBusinessCore]`: Registers `IPdfDocumentRenderer` -> `QuestPdfDocumentRenderer` and `IExcelExporter` -> `ClosedXmlExcelExporter` as singletons in `IServiceCollection`.
- Remaining contract and DTO files have no runtime side effects.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
