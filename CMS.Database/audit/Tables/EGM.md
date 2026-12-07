# CMS.Database/audit/Tables

## Overview
Defines the yearly partitioned entity audit trail table and the India DPDP Act 2023 consent and erasure request ledger tables under the `audit` schema.

## Interface
- `[AuditLog.sql:audit.AuditLog]`: Yearly partitioned immutable entity audit trail (`AuditLogId`, `CreatedAtUtc` composite PK; `ModuleCode`, `EntityName`, `EntityId`, `Action`, `UserId`, `UserName`, `UserRole`, `OldValuesJson`, `NewValuesJson`, `IpAddress`, `CorrelationId`, `IsPiiScrubbed`; indexes `IX_audit_AuditLog_Entity`, `IX_audit_AuditLog_User`, `IX_audit_AuditLog_CreatedAtUtc`).
- `[DpdpTables.sql:audit.DpdpConsentRecords]`: DPDP consent ledger (`ConsentId` PK, `StudentId`, `SubjectName`, `ConsentScope`, `IsGranted`, `IsAdultSelfConsent`, `GuardianName`, `RecordedAtUtc`).
- `[DpdpTables.sql:audit.DpdpErasureRequests]`: DPDP Two-Tier erasure request ledger (`ErasureRequestId` PK, `StudentId`, `EnrolmentNo`, `Reason`, `Status`, `ProcessedByUserId`, `ProcessedAtUtc`, `CreatedAtUtc`).

## Invariants
- `audit.AuditLog` primary key `PK_audit_AuditLog` is composite clustered on `(AuditLogId, CreatedAtUtc)` aligned on partition scheme `PS_AuditLog_Yearly(CreatedAtUtc)`, with all three nonclustered indexes also partition-aligned (`IX_audit_AuditLog_User` filtered `WHERE UserId IS NOT NULL`).
- `audit.AuditLog` enforces `NOT NULL` on `AuditLogId`, `ModuleCode`, `EntityName`, `EntityId`, `Action`, `IsPiiScrubbed` (default `0`), and `CreatedAtUtc` (default `SYSUTCDATETIME()`).
- `audit.DpdpConsentRecords` enforces `PK_audit_DpdpConsentRecords` and `IsAdultSelfConsent` default `1`.
- `audit.DpdpErasureRequests` enforces `PK_audit_DpdpErasureRequests` and `CK_audit_Erasure_Status` (`Pending`, `Completed`, `Rejected`; default `Pending`).

## Side Effects
- Static DDL definitions creating `audit.AuditLog`, `audit.DpdpConsentRecords`, `audit.DpdpErasureRequests`, constraints, defaults, and partition-aligned indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
