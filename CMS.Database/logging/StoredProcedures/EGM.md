# CMS.Database/logging/StoredProcedures

## Overview
Provides the TVP bulk-insert stored procedure in the `logging` schema for batching structured application logs into `logging.AppLogs`.

## Interface
- `[usp_LOG_AppLogs_BulkInsert.sql:logging.usp_LOG_AppLogs_BulkInsert]`: Param `@Logs` (`[logging].[AppLogTableType] READONLY`); inserts batch rows into `[logging].[AppLogs]` and returns `@@ROWCOUNT AS [InsertedCount]`.

## Invariants
- Enforces `SET NOCOUNT ON`.
- Accepts `@Logs` as `READONLY` TVP and explicitly maps all 10 columns including caller-supplied `TimeStamp`.

## Side Effects
- INSERT batch rows into `[logging].[AppLogs]` from `@Logs`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
