# CMS.Models.Attendance

## Overview
Dependency-free constants and DTO contracts for Module 07 Attendance (`FR-ATT-01..06`), covering student rosters, period attendance sessions and markings, subject attendance summaries, daily absentees, monthly registers, exam eligibility, condonation workflows, and biometric punch logs.

## Interface
- `[AttendanceDtos.cs:AttendanceConstants]`: Static status codes (`Present = "P"`, `Absent = "A"`, `Leave = "L"`, `OnDuty = "O"`), thresholds (`DefaultShortageThresholdPercent = 75.00m`, `DefaultCondonationMinPercent = 65.00m`), timing constants (`DefaultAlertCooldownHours = 168`, `DefaultBiometricDebounceSeconds = 60`), and arrays `ValidStatuses`, `CondonationStatuses`, `BiometricDirections`.
- `[AttendanceDtos.cs:StudentRosterItemDto]`: Roster item mapping student to section, academic year, and `LabBatchCode` (default `"ALL"`).
- `[AttendanceDtos.cs:AttendanceSessionSummaryDto]`: Session header with timetable/course/faculty/slot metadata, `EditWindowExpiresAtUtc`, `IsLocked`, HOD override details, and P/A/L/O counts.
- `[AttendanceDtos.cs:AttendanceRecordDto]`: Individual student attendance entry (`AttendanceRecordId`, `SessionId`, `StudentId`, `Status`, `Remarks`, `UpdatedAtUtc`).
- `[AttendanceDtos.cs:AttendanceSessionDetailDto]`: Composite DTO pairing `Session` (`AttendanceSessionSummaryDto`) with `Records` (`List<AttendanceRecordDto>`).
- `[AttendanceDtos.cs:StudentAttendanceMarkInput]` and `[AttendanceDtos.cs:CapturePeriodAttendanceRequest]`: Input contracts for capturing period attendance with optional `IsHodOverride` and `OverrideReason`.
- `[AttendanceDtos.cs:CapturePeriodAttendanceResultDto]`: Result returning `SessionId`, `MarkedCount`, and `AlertsDispatchedCount`.
- `[AttendanceDtos.cs:StudentSubjectAttendanceDto]`, `[AttendanceDtos.cs:DailyAbsenteeItemDto]`, and `[AttendanceDtos.cs:MonthlyRegisterEntryDto]`: Reporting contracts for subject-wise percentages, daily absentees, and monthly registers.
- `[AttendanceDtos.cs:ExamAttendanceEligibilityDto]`: Exam eligibility summary (`OverallPercent`, `HasApprovedCondonation`, `EligibilityStatus` defaulting to `"Eligible"`).
- `[AttendanceDtos.cs:CondonationRequestDto]`, `[AttendanceDtos.cs:CreateCondonationRequest]`, and `[AttendanceDtos.cs:ReviewCondonationRequest]`: Condonation workflow contracts (`Pending`, `Approved`, `Rejected`).
- `[AttendanceDtos.cs:BiometricPunchInput]`, `[AttendanceDtos.cs:BiometricBatchImportRequest]`, `[AttendanceDtos.cs:BiometricImportResultDto]`, and `[AttendanceDtos.cs:BiometricPunchLogDto]`: Biometric punch import and log contracts (`DeviceId` default `"BIO-GATE-01"`, `Direction` default `"IN"`, `SourceFormat` default `"CSV"`).

## Invariants
- None (pure dependency-free POCOs and static threshold/status constants; no runtime validation attributes or enforcement methods).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
