# CMS.Database/Scripts/PostDeployment

## Overview
Master SSDT post-deployment orchestration script that configures least-privilege schema and logging role permissions and sequentially executes all 14 module seed scripts in dependency order.

## Interface
- `[Script.PostDeployment.sql]`: SQLCMD post-deployment script granting schema `EXECUTE` permissions to `cms_app`, granting scoped logging permissions to `cms_log_writer`, and executing `.\Seeds\01_Auth_Seed.sql` through `.\Seeds\14_ReportsAudit_Menu_Seed.sql`.
- `Seeds`: [./Seeds/EGM.md](./Seeds/EGM.md) - 14 idempotent SQLCMD seed scripts populating RBAC, master data, and non-prod Indian academic datasets.

## Invariants
- `cms_app` receives `EXECUTE` permissions only across all 14 schemas (`auth`, `mst`, `adm`, `sis`, `fac`, `tt`, `att`, `exam`, `fee`, `lib`, `ht`, `comm`, `audit`, `logging`) with no direct table DML grants.
- `cms_log_writer` receives `SELECT, INSERT` only on `[logging].[AppLogs]` and `EXECUTE` on `[logging].[usp_LOG_AppLogs_BulkInsert]` and `[logging].[AppLogTableType]` (CR #3).
- Seed scripts execute strictly in order `01` through `14` via SQLCMD `:r` includes.

## Side Effects
- Grants schema `EXECUTE` permissions to `[cms_app]` and logging object permissions to `[cms_log_writer]`.
- Executes all 14 seed scripts in `./Seeds/`, mutating reference and non-prod demo rows across all 14 database schemas.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
