# CMS.Models.Audit

## Overview
Provides audit log entry and paginated search request contracts shared across data access, business, API, and web BFF layers for compliance and change-history inspection.

## Interface
- `[AuditLogDtos.cs:AuditLogEntryDto]`: Audit record contract (`AuditLogId`, `ModuleCode`, `EntityName`, `EntityId`, `Action`, `UserId`, `UserName`, `UserRole`, `OldValuesJson`, `NewValuesJson`, `IpAddress`, `CorrelationId`, `IsPiiScrubbed`, `CreatedAtUtc`).
- `[AuditLogDtos.cs:AuditLogSearchRequestDto]`: Search filter contract inheriting `[../Common/PagedModels.cs:PagedRequest]` with filters `ModuleCode`, `EntityName`, `EntityId`, `Action`, `UserId`, `FromUtc`, `ToUtc`, and `CorrelationId`.

## Invariants
- `[AuditLogDtos.cs:AuditLogSearchRequestDto]` inherits `PagedRequest.Normalize(int maxPageSize = 200)` for pagination bounds clamping (`PageNumber >= 1`, `1 <= PageSize <= maxPageSize`).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
