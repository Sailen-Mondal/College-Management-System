# CMS.Database/logging/Types

## Overview
Defines the user-defined table type in the `logging` schema used as a Table-Valued Parameter (TVP) for batched structured application log writes.

## Interface
- `[AppLogTableType.sql:logging.AppLogTableType]`: TVP user-defined table type (`Message`, `MessageTemplate`, `Level` NOT NULL, `TimeStamp` NOT NULL, `Exception`, `Properties`, `CorrelationId`, `UserId`, `SourceContext`, `RequestPath`).

## Invariants
- Enforces `NOT NULL` on `Level` and `TimeStamp`; all other columns allow `NULL`.
- Granted `EXECUTE` permission to `cms_log_writer` in `Script.PostDeployment.sql`.

## Side Effects
- Static DDL definition creating user-defined table type `[logging].[AppLogTableType]`; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
