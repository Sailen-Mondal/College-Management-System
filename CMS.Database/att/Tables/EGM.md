# CMS.Database/att/Tables

## Overview
Defines the relational tables for the attendance (`att`) schema, supporting timetable-linked period sessions, per-student markings, cached section rosters, low-attendance alert cooldown tracking, condonation requests, and staff biometric punch logs.

## Interface
- `[AttendanceSessions.sql:att.AttendanceSessions]`: Period attendance session headers (`SessionId` PK, `TimetableEntryId`, `AcademicYearId`, `SemesterNumber`, `SectionId`, `CourseId`, `FacultyId`, `PeriodSlotId`, `AttendanceDate`, `EditWindowExpiresAtUtc`, `IsLocked`, `OverrideReason`, `OverrideApprovedByUserId`, `OverrideApprovedAtUtc`, `CreatedByUserId`, `CreatedAtUtc`, `UpdatedAtUtc`; index `IX_att_AttendanceSessions_Lookup`).
- `[AttendanceRecords.sql:att.AttendanceRecords]`: Per-student attendance markings per session (`AttendanceRecordId` PK, `SessionId`, `StudentId`, `EnrolmentNo`, `StudentName`, `Status`, `Remarks`, `UpdatedAtUtc`; index `IX_att_AttendanceRecords_Student`).
- `[StudentRosters.sql:att.StudentRosters]`: Decoupled section-scoped student roster cache (`RosterId` PK, `StudentId`, `EnrolmentNo`, `StudentName`, `SectionId`, `AcademicYearId`, `LabBatchCode`, `StudentEmail`, `ParentMobile`, `IsActive`).
- `[AttendanceThresholdAlerts.sql:att.AttendanceThresholdAlerts]`: Low-attendance (<75%) alert dispatch and cooldown tracking (`AlertId` PK, `AcademicYearId`, `StudentId`, `CourseId`, `CurrentPercent`, `ThresholdPercent`, `Channel`, `Recipient`, `OutboxJobId`, `AlertSentAtUtc`, `CooldownUntilUtc`; index `IX_att_Alerts_CooldownLookup`).
- `[CondonationRequests.sql:att.CondonationRequests]`: 65%-74.99% attendance condonation applications and approval audit (`CondonationRequestId` PK, `AcademicYearId`, `SemesterNumber`, `StudentId`, `EnrolmentNo`, `StudentName`, `CourseId`, `CurrentPercent`, `Reason`, `Status`, `ReviewedByUserId`, `ReviewerRemarks`, `CreatedAtUtc`, `ReviewedAtUtc`).
- `[BiometricPunchLogs.sql:att.BiometricPunchLogs]`: Staff biometric IN/OUT punch log (`PunchLogId` PK, `FacultyId`, `EmployeeCode`, `DeviceId`, `PunchTimeUtc`, `Direction`, `SourceFormat`, `ImportedAtUtc`; index `IX_att_Biometric_Debounce`).

## Invariants
- `att.AttendanceSessions` enforces `UQ_att_AttendanceSessions_EntryDate` on `(TimetableEntryId, AttendanceDate)`, `IsLocked` default `0`, and FKs to `tt.TimetableEntries`, `mst.AcademicYears`, `mst.Sections`, `mst.Courses`, `fac.FacultyProfiles`, and `tt.PeriodSlots`.
- `att.AttendanceRecords` enforces `FK_att_AttendanceRecords_Session`, `UQ_att_AttendanceRecords_SessionStudent` on `(SessionId, StudentId)`, and `CK_att_AttendanceRecords_Status` (`P`, `A`, `L`, `O`).
- `att.StudentRosters` enforces `UQ_att_StudentRosters_StudentSection` on `(StudentId, SectionId, AcademicYearId)`, FKs to `mst.Sections` and `mst.AcademicYears`, `CK_att_StudentRosters_LabBatch` (`ALL`, `A`, `B`, `C`; default `ALL`), and `IsActive` default `1`.
- `att.AttendanceThresholdAlerts` enforces FKs to `mst.AcademicYears` and `mst.Courses` with `ThresholdPercent` default `75.00`.
- `att.CondonationRequests` enforces FKs to `mst.AcademicYears` and `mst.Courses` (nullable), and `CK_att_Condonation_Status` (`Pending`, `Approved`, `Rejected`; default `Pending`).
- `att.BiometricPunchLogs` enforces nullable FK to `fac.FacultyProfiles`, `CK_att_Biometric_Direction` (`IN`, `OUT`; default `IN`), and `SourceFormat` default `CSV`.

## Side Effects
- Static DDL definitions creating six `[att]` schema tables, constraints, defaults, and nonclustered indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
