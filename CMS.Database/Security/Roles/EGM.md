# CMS.Database/Security/Roles

## Overview
Defines the least-privilege database roles in `CMS.Database` separating standard application stored-procedure execution from isolated structured log ingestion (CR #3).

## Interface
- `[cms_app.sql:cms_app]`: Application database role restricted to `EXECUTE` permissions on stored procedures across the 14 schemas.
- `[cms_log_writer.sql:cms_log_writer]`: Isolated structured logging role granted scoped access to `[logging].[AppLogs]` and `[logging].[usp_LOG_AppLogs_BulkInsert]`.

## Invariants
- Both roles `[cms_app]` and `[cms_log_writer]` are created with `AUTHORIZATION [dbo]`.
- Role permission grants are centralized in `Scripts/PostDeployment/Script.PostDeployment.sql`, not in these role DDL files.

## Side Effects
- Static DDL definitions creating database roles `[cms_app]` and `[cms_log_writer]`; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
