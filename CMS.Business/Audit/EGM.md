# Audit (`CMS.Business/Audit`)

## Overview
Implements statutory audit trail ingestion and search services for `CMS.Business`. `SqlAuditService` fulfills the cross-cutting `IAuditService` contract by normalizing, truncating, and persisting audit records, while `AuditQueryService` validates filter criteria and queries paged audit log entries for compliance reporting.

## Interface
- `[IAuditQueryService.cs:IAuditQueryService]`: Public query contract exposing `SearchAsync(AuditLogSearchRequestDto request, CancellationToken cancellationToken = default)`.
- `[AuditQueryService.cs:AuditQueryService]`: Sealed implementation of `IAuditQueryService` taking `IAuditRepository`.
- `[SqlAuditService.cs:SqlAuditService]`: Sealed implementation of `IAuditService` taking `IAuditRepository` and optional `ICurrentUserContext`.
- Subdirectories: None.

## Invariants
- `[AuditQueryService.cs:AuditQueryService]` & `[SqlAuditService.cs:SqlAuditService]`: Throw `ArgumentNullException` if `auditRepository` is null.
- `[AuditQueryService.cs:SearchAsync]`: Throws `ArgumentNullException` if `request` is null; throws `ArgumentException` if `FromUtc` and `ToUtc` are both set and `FromUtc > ToUtc`; normalizes pagination via `request.Normalize(200)` and trims/uppercases `ModuleCode` and `Action`.
- `[SqlAuditService.cs:WriteAsync]`: Throws `ArgumentNullException` if `entry` is null; requires non-whitespace `Action`, `EntityName`, and `EntityId` (`ArgumentException`); derives `ModuleCode` from schema prefix before the first `.` in `EntityName` (default `"SYS"`).
- `[SqlAuditService.cs:WriteAsync]`: Truncates persisted fields to schema bounds (`EntityName` 128, `ModuleCode` 32, `EntityId` 64, `Action` 32 uppercase, `UserName` 150, `UserRole` 64, `IpAddress` 45, `CorrelationId` 64) and falls back from `entry` fields to `ICurrentUserContext`.

## Side Effects
- Database read via `IAuditRepository.SearchAsync` in `AuditQueryService.SearchAsync`.
- Database insert via `IAuditRepository.InsertAsync` in `SqlAuditService.WriteAsync`.
- In-place normalization of `AuditLogSearchRequestDto` filter fields in `AuditQueryService.SearchAsync`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
