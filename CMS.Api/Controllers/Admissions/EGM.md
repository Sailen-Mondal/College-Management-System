# Admissions Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 03 Admissions, exposing anonymous applicant workflows (cycle listing, application submission, document upload, payment recording, status tracking) alongside authenticated staff endpoints for cycle configuration, application listing, scrutiny stage transitions, merit list generation, and analytics.

## Interface
- `[AdmissionsController.cs:AdmissionsController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/admissions")]`; constructor `AdmissionsController(IAdmissionsService service, IServiceProvider serviceProvider)`.
- `[AdmissionsController.cs:ListCycles]` - `[AllowAnonymous]`, `[HttpGet("cycles")]`; lists active or configured admission cycles.
- `[AdmissionsController.cs:UpsertCycle]` - `[HttpPost("cycles")]`; creates or updates an admission cycle.
- `[AdmissionsController.cs:ListApplications]` - `[HttpGet("applications")]`; lists applications for administrative review.
- `[AdmissionsController.cs:TrackApplication]` - `[AllowAnonymous]`, `[HttpGet("track")]`; tracks application status for applicants.
- `[AdmissionsController.cs:SubmitApplication]` - `[AllowAnonymous]`, `[HttpPost("apply")]`; submits a new admission application.
- `[AdmissionsController.cs:UploadDocument]` - `[AllowAnonymous]`, `[HttpPost("applications/{applicationId:long}/documents")]`; uploads an applicant document.
- `[AdmissionsController.cs:RecordPayment]` - `[AllowAnonymous]`, `[HttpPost("applications/{applicationId:long}/payment")]`; records an application fee payment.
- `[AdmissionsController.cs:TransitionStage]` - `[HttpPost("applications/{applicationId:long}/stage")]`; transitions application scrutiny stage.
- `[AdmissionsController.cs:GenerateMeritList]` - `[HttpPost("cycles/{cycleId:long}/merit-list")]`; generates the cycle merit list.
- `[AdmissionsController.cs:GetAnalytics]` - `[HttpGet("analytics")]`; returns admission analytics summary.
- `[AdmissionsValidators.cs:UpsertAdmissionCycleValidator]` - `AbstractValidator<UpsertAdmissionCycleRequest>` enforcing `AcademicYearId > 0`, `ProgramId > 0`, `CycleCode` (non-empty, max 32), `Title` (non-empty, max 150), and `TotalIntake > 0`.
- `[AdmissionsValidators.cs:SubmitApplicationValidator]` - `AbstractValidator<SubmitApplicationRequest>` enforcing `CycleId > 0`, `FullName` (non-empty, max 150), `Email` (non-empty, email, max 256), `Mobile` (non-empty, max 20), `TwelfthPercent` (0..100), and `EntranceScore >= 0`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` guards all endpoints except `ListCycles`, `TrackApplication`, `SubmitApplication`, `UploadDocument`, and `RecordPayment`, which are explicitly marked `[AllowAnonymous]`.
- `UploadDocument` enforces `file != null`, `file.Length > 0`, and `file.Length <= 2 * 1024 * 1024` (2 MB), throwing `ArgumentException` otherwise; defaults null `file.ContentType` to `"application/octet-stream"`.
- `UpsertCycle` and `SubmitApplication` resolve optional `IValidator<T>` from `IServiceProvider` and invoke `ValidateAndThrowAsync`.
- `TransitionStage` catches `InvalidOperationException` and returns HTTP 409 Conflict (`"Admission Transition Conflict"`) wrapped in `ApiEnvelope<T>.Fail`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates read, persistence, merit-list, and workflow operations to `IAdmissionsService` (`ListCyclesAsync`, `UpsertCycleAsync`, `ListApplicationsAsync`, `TrackApplicationAsync`, `SubmitApplicationAsync`, `UploadDocumentAsync`, `RecordApplicationPaymentAsync`, `TransitionStageAsync`, `GenerateMeritListAsync`, `GetAnalyticsSummaryAsync`).
- `UploadDocument` opens and disposes a read stream on the uploaded `IFormFile`.
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
