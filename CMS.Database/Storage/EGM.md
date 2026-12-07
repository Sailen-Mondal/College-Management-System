# CMS.Database/Storage

## Overview
Defines yearly SQL Server table partitioning storage objects used by `audit.AuditLog` to support 7-year statutory audit retention from 2025 through 2032.

## Interface
- `[PF_AuditLog_Yearly.sql:PF_AuditLog_Yearly]`: `RANGE RIGHT` partition function on `DATETIME2(7)` with annual boundaries `'2025-01-01T00:00:00.0000000'` through `'2032-01-01T00:00:00.0000000'`.
- `[PS_AuditLog_Yearly.sql:PS_AuditLog_Yearly]`: Partition scheme on `PF_AuditLog_Yearly` mapping `ALL` partitions `TO ([PRIMARY])`.

## Invariants
- `PF_AuditLog_Yearly` defines 8 annual `DATETIME2(7)` `RANGE RIGHT` boundary values (2025..2032).
- `PS_AuditLog_Yearly` maps all partitions to `[PRIMARY]` for LocalDB and Azure SQL compatibility.

## Side Effects
- Static DDL definitions creating partition function `[PF_AuditLog_Yearly]` and partition scheme `[PS_AuditLog_Yearly]`; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
