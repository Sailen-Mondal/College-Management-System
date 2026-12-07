# CMS.Database/logging/Tables

## Overview
Defines the structured application log table in the `logging` schema written exclusively by the isolated `cms_log_writer` role or via `logging.usp_LOG_AppLogs_BulkInsert` (CR #3).

## Interface
- `[AppLogs.sql:logging.AppLogs]`: Structured Serilog/application log table (`Id` PK IDENTITY, `Message`, `MessageTemplate`, `Level` NOT NULL, `TimeStamp` NOT NULL default `SYSUTCDATETIME()`, `Exception`, `Properties`, `CorrelationId`, `UserId`, `SourceContext`, `RequestPath`; indexes `IX_logging_AppLogs_TimeStamp`, filtered `IX_logging_AppLogs_CorrelationId`).

## Invariants
- Enforces `PK_logging_AppLogs` clustered on `Id`, `NOT NULL` on `Id`, `Level`, and `TimeStamp`.
- `IX_logging_AppLogs_CorrelationId` is filtered `WHERE CorrelationId IS NOT NULL`.
- Isolated write access: only `cms_log_writer` receives direct `SELECT, INSERT` on `[logging].[AppLogs]` (configured in `Script.PostDeployment.sql`).

## Side Effects
- Static DDL definition creating `[logging].[AppLogs]`, primary key, default constraint, and nonclustered indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
