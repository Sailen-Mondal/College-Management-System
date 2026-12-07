# CMS.DataAccess/Audit

## Overview
Provides the ADO.NET data-access DTO, repository interface, and SQL Server stored-procedure implementation for Module 14 audit logging (`audit` schema), enabling append-only audit trail recording and filtered paginated searches.

## Interface
- `[AuditRepository.cs:AuditLogInsertDto]` - Input record carrying `ModuleCode`, `EntityName`, `EntityId`, `Action`, actor metadata, `OldValuesJson`, `NewValuesJson`, `IpAddress`, and `CorrelationId`.
- `[AuditRepository.cs:IAuditRepository]` - Repository contract exposing `InsertAsync` and `SearchAsync`.
- `[AuditRepository.cs:SqlAuditRepository]` - Sealed implementation defining `InsertStoredProcedure` (`audit.usp_AUD_AuditLog_Insert`) and `SearchStoredProcedure` (`audit.usp_AUD_AuditLog_Search`), executing both via `ISqlHelper`.

## Invariants
- `SqlAuditRepository` requires a non-null `ISqlHelper` instance at construction.
- `InsertAsync` and `SearchAsync` validate non-null inputs; `SearchAsync` calls `request.Normalize(200)` to enforce a maximum page size of `200`.
- `FromUtc` and `ToUtc` filters are converted to UTC `DateTime` with `SqlDbType.DateTime2` scale `7`, and `CreatedAtUtc` is materialized as `DateTimeOffset` with `DateTimeKind.Utc`.
- Blank filter strings are normalized to `null` before passing to `audit.usp_AUD_AuditLog_Search`.

## Side Effects
- Inserts audit log rows via `audit.usp_AUD_AuditLog_Insert` and executes paginated queries via `audit.usp_AUD_AuditLog_Search` against the `[audit]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
