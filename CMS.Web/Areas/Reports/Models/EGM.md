# CMS.Web/Areas/Reports/Models

## Overview
Strongly typed MVC ViewModels for the Reports area (`CMS.Web/Areas/Reports`). Separates filter/pagination state and static lookup lists for the Audit Log Viewer (`AuditLogViewerViewModel`) from executive KPI, NAAC profile, and DPDP compliance state (`MisAndDpdpViewModel`).

## Interface
- `AuditLogViewerViewModel.cs:AuditLogViewerViewModel` - `public class` holding audit query filters (`ModuleCode`, `EntityName`, `Action`, `SearchTerm`, `CorrelationId`, `FromUtc`, `ToUtc`), `PageNumber` (`1`), `PageSize` (`25`), `ApiConnected`, `ErrorMessage`, `Logs` (`PagedResult<AuditLogEntryDto>`), `ModuleOptions` (14 module codes), and `ActionOptions` (16 action names).
- `MisAndDpdpViewModel.cs:MisAndDpdpViewModel` - `public sealed class` holding `StatusMessage`, `ErrorMessage`, `ApiConnected`, `Kpis` (`ExecutiveKpiSummaryDto`), `NaacPrograms` (`List<NaacProgramProfileDto>`), `Consents` (`List<DpdpConsentRecordDto>`), and `Erasures` (`List<DpdpErasureRequestDto>`).

## Invariants
- All string properties, DTO wrappers, and collections initialize to non-null defaults on construction.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
