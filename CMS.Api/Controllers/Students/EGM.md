# Students Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 04 Student Information System, providing student directory search/export, student detail and 360 profile views, student upsert, bulk promotion, status updates, certificate listing and PDF issuance, and parent-ward linking.

## Interface
- `[StudentsController.cs:StudentsController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/students")]`; constructor `StudentsController(IStudentService service, IServiceProvider serviceProvider)`.
- `[StudentsController.cs:ListStudents]` - `[HttpGet]`; lists students matching filter criteria.
- `[StudentsController.cs:GetStudent]` - `[HttpGet("{studentId:long}")]`; retrieves a student record.
- `[StudentsController.cs:GetStudent360]` - `[HttpGet("{studentId:long}/360")]`; retrieves student 360-degree profile.
- `[StudentsController.cs:UpsertStudent]` - `[HttpPost]`; creates or updates a student record.
- `[StudentsController.cs:BulkPromote]` - `[HttpPost("promote")]`; promotes students across semesters.
- `[StudentsController.cs:UpdateStatus]` - `[HttpPatch("{studentId:long}/status")]`; updates student status.
- `[StudentsController.cs:ListCertificates]` - `[HttpGet("certificates")]`; lists issued certificates.
- `[StudentsController.cs:IssueCertificate]` - `[HttpPost("certificates/issue")]`; generates and returns a student certificate PDF.
- `[StudentsController.cs:ListParentWards]` - `[HttpGet("parent-wards")]`; lists parent-ward links.
- `[StudentsController.cs:LinkParentWard]` - `[HttpPost("parent-wards")]`; creates a parent-ward link.
- `[StudentsController.cs:ExportStudents]` - `[HttpGet("export")]`; exports student directory as `.xlsx`.
- `[StudentsValidators.cs:UpsertStudentValidator]` - `AbstractValidator<UpsertStudentRequest>`.
- `[StudentsValidators.cs:BulkPromoteValidator]` - `AbstractValidator<BulkPromoteStudentsRequest>`.
- `[StudentsValidators.cs:IssueCertificateValidator]` - `AbstractValidator<IssueCertificateRequest>`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` applies to all endpoints (no endpoint-level role or policy attributes).
- `ValidateAsync<T>` resolves optional `IValidator<T>` from `IServiceProvider` and runs `ValidateAndThrowAsync` on `UpsertStudent`, `BulkPromote`, and `IssueCertificate` (`UpdateStatus` and `LinkParentWard` do not invoke `ValidateAsync`).
- `StudentsValidators` enforce `CurrentSemester`/`FromSemester`/`ToSemester` in `1..12`, valid email/mobile, `StudentConstants.PromotionDecisions`, and `StudentConstants.CertificateTypes`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates student, promotion, certificate, parent-ward, and export operations to `IStudentService`.
- `IssueCertificate` returns a PDF file download (`{certNo}.pdf`, `application/pdf`).
- `ExportStudents` returns an Excel file download (`cms-students-directory.xlsx`, `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`).
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
