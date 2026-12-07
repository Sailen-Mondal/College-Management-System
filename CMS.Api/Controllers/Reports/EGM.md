# Reports Controllers

## Overview
REST API v1 controllers and FluentValidation query validator for audit log searching (`api/v1/audit`) and Module 14 MIS KPIs, NAAC profile reporting/exports, and DPDP consent and erasure workflows (`api/v1/reports`).

## Interface
- `[AuditLogsController.cs:AuditLogSearchRequestValidator]` - `AbstractValidator<AuditLogSearchRequestDto>` validating optional filter lengths, `PageNumber >= 1`, `PageSize` (1..200), and `ToUtc >= FromUtc`.
- `[AuditLogsController.cs:AuditLogsController]` - `[ApiController]`, `[Authorize(Policy = "RequireAuditViewer")]`, `[Route("api/v1/audit")]`; constructor `AuditLogsController(IAuditQueryService auditQueryService, IValidator<AuditLogSearchRequestDto> validator)`.
- `[AuditLogsController.cs:Search]` - `[HttpGet("logs")]`; searches paginated audit log entries.
- `[MisAndDpdpController.cs:MisAndDpdpController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/reports")]`; constructor `MisAndDpdpController(IMisAndDpdpService service)`.
- `[MisAndDpdpController.cs:GetKpis]` - `[HttpGet("kpis")]`; returns MIS KPI summary.
- `[MisAndDpdpController.cs:GetNaac]` - `[HttpGet("naac")]`; returns NAAC profile data.
- `[MisAndDpdpController.cs:ExportNaacExcel]` - `[HttpGet("naac/export-excel")]`; exports NAAC summary as `.xlsx`.
- `[MisAndDpdpController.cs:ExportNaacPdf]` - `[HttpGet("naac/export-pdf")]`; exports NAAC summary as `.pdf`.
- `[MisAndDpdpController.cs:ListConsents]` - `[HttpGet("dpdp/consents")]`; lists DPDP consent records.
- `[MisAndDpdpController.cs:RecordConsent]` - `[HttpPost("dpdp/consents")]`; records a DPDP consent entry.
- `[MisAndDpdpController.cs:ListErasures]` - `[HttpGet("dpdp/erasures")]`; lists DPDP erasure requests/records.
- `[MisAndDpdpController.cs:ExecuteErasure]` - `[HttpPost("dpdp/erasure")]`; executes a DPDP data erasure workflow.

## Invariants
- `AuditLogsController` constructor guards `auditQueryService` and `validator` with `ArgumentNullException.ThrowIfNull`; `MisAndDpdpController` guards `service` with `ArgumentNullException.ThrowIfNull`.
- `AuditLogsController` enforces `[Authorize(Policy = "RequireAuditViewer")]`; `MisAndDpdpController` enforces class-level `[Authorize]` (no endpoint-level policies or FluentValidation calls).
- `AuditLogsController.Search` invokes `_validator.ValidateAndThrowAsync(request, cancellationToken)` before querying.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- `AuditLogsController` queries `IAuditQueryService.SearchAsync`.
- `MisAndDpdpController` delegates MIS, NAAC, and DPDP operations to `IMisAndDpdpService` and returns binary downloads (`cms-naac-summary.xlsx` as `application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, `cms-naac-summary.pdf` as `application/pdf`).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
