# CMS.Database/att/Types

## Overview
Defines the user-defined table type for the attendance (`att`) schema used as a Table-Valued Parameter (TVP) for atomic period attendance submissions.

## Interface
- `[AttendanceRecordTableType.sql:att.AttendanceRecordTableType]`: TVP user-defined table type with columns `StudentId` (`BIGINT NOT NULL`), `EnrolmentNo` (`NVARCHAR(32) NOT NULL`), `StudentName` (`NVARCHAR(150) NOT NULL`), `Status` (`NCHAR(1) NOT NULL`), and `Remarks` (`NVARCHAR(200) NULL`).

## Invariants
- `StudentId`, `EnrolmentNo`, `StudentName`, and `Status` are `NOT NULL`; `Remarks` allows `NULL`.
- Passed as `READONLY` into `att.usp_ATT_Session_SaveMarkings`.

## Side Effects
- Static DDL definition creating user-defined table type `[att].[AttendanceRecordTableType]`; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
