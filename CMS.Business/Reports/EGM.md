# Reports (`CMS.Business/Reports`)

## Overview
Implements executive MIS KPI summaries, NAAC/AICTE regulatory program profiles with Excel and PDF export, and DPDP Act consent and erasure compliance workflows.

## Interface
- `[MisAndDpdpService.cs:IMisAndDpdpService]`: Public service contract (`GetKpiSummaryAsync`, `GetNaacProfileAsync`, `ExportNaacExcelAsync`, `ExportNaacPdfAsync`, `ListConsentsAsync`, `RecordConsentAsync`, `ListErasuresAsync`, `ExecuteDpdpErasureAsync`).
- `[MisAndDpdpService.cs:MisAndDpdpService]`: Sealed implementation of `IMisAndDpdpService` taking `IMisAndDpdpRepository`, `IPdfDocumentRenderer`, `IExcelExporter`, and optional `ICurrentUserContext` and `IAuditService`.
- Subdirectories: None.

## Invariants
- `[MisAndDpdpService.cs:MisAndDpdpService]`: Throws `ArgumentNullException` if `repository`, `pdfRenderer`, or `excelExporter` is null; mutating methods null-guard `request`.
- `[MisAndDpdpService.cs:EnsureReportsAccess]`: When authenticated, KPI, NAAC, and consent operations require `SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `HOD`, `EXAM_CONTROLLER`, or `ACCOUNTANT` (`UnauthorizedAccessException`).
- `[MisAndDpdpService.cs:EnsureDpdpAdmin]`: When authenticated, `ListErasuresAsync` and `ExecuteDpdpErasureAsync` require `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` (`UnauthorizedAccessException`).
- `[MisAndDpdpService.cs:ExecuteDpdpErasureAsync]`: Throws `KeyNotFoundException` if `ProcessErasureAsync` returns `<= 0`.

## Side Effects
- Database reads/writes through `IMisAndDpdpRepository`.
- In-memory Excel (`IExcelExporter.Export`) and PDF (`IPdfDocumentRenderer.RenderDocument`) generation for NAAC reports.
- Audit trail writes via optional `IAuditService.WriteAsync` for `DPDP_CONSENT` (`audit.DpdpConsentRecords`) and `DPDP_ERASURE_COMPLETED` (`audit.DpdpErasureRequests`).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
