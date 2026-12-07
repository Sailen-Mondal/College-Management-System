# CMS.Database/att

## Overview
Groups the database user-defined table types, tables, and stored procedures for the Attendance (`att`) schema, covering timetable-linked attendance sessions, TVP batch markings, section rosters, 168-hour alert cooldowns, condonation requests, and debounced staff biometric punch logs.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 15 stored procedures for roster listing, atomic TVP attendance capture, percentage/register reporting, exam eligibility, condonation workflows, alert cooldowns, and biometric ingestion.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 6 tables (`AttendanceSessions`, `AttendanceRecords`, `StudentRosters`, `AttendanceThresholdAlerts`, `CondonationRequests`, `BiometricPunchLogs`) enforcing session, status, and lab-batch constraints.
- `Types`: [./Types/EGM.md](./Types/EGM.md) - Defines `att.AttendanceRecordTableType` TVP for atomic period marking submissions.
