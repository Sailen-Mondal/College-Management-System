# CMS.DataAccess/Attendance

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 07 Attendance (`att` schema), covering section rosters, session attendance marking via Table-Valued Parameters (TVP), percentage calculations, alert cooldown tracking, daily absentees, monthly registers, exam eligibility summaries, condonation workflows, and biometric punch logs.

## Interface
- `[IAttendanceRepository.cs:IAttendanceRepository]` - Repository contract exposing `ListRosterBySectionAsync`, `ListSessionsAsync`, `GetSessionByIdAsync`, `ListSessionRecordsAsync`, `SaveSessionMarkingsAsync`, `ListStudentPercentagesAsync`, `TryRecordAlertWithCooldownAsync`, `ListDailyAbsenteesAsync`, `ListMonthlyRegisterAsync`, `GetExamEligibilitySummaryAsync`, `ListCondonationsAsync`, `CreateCondonationAsync`, `ReviewCondonationAsync`, `InsertBiometricPunchWithDebounceAsync`, and `ListBiometricPunchesAsync`.
- `[SqlAttendanceRepository.cs:SqlAttendanceRepository]` - Sealed implementation executing `att.usp_ATT_Roster_ListBySection`, `att.usp_ATT_Session_List`, `att.usp_ATT_Session_GetById`, `att.usp_ATT_Session_ListRecords`, `att.usp_ATT_Session_SaveMarkings`, `att.usp_ATT_StudentPercentage_List`, `att.usp_ATT_Alert_TryRecordCooldown`, `att.usp_ATT_DailyAbsentees_List`, `att.usp_ATT_MonthlyRegister_List`, `att.usp_ATT_ExamEligibility_GetSummary`, `att.usp_ATT_Condonation_List`, `att.usp_ATT_Condonation_Create`, `att.usp_ATT_Condonation_Review`, `att.usp_ATT_Biometric_InsertWithDebounce`, and `att.usp_ATT_Biometric_List`.

## Invariants
- `SqlAttendanceRepository` requires a non-null `ISqlHelper` instance at construction.
- `SaveSessionMarkingsAsync`, `CreateCondonationAsync`, and `InsertBiometricPunchWithDebounceAsync` reject null inputs via `ArgumentNullException.ThrowIfNull`.
- `SaveSessionMarkingsAsync` binds `@Records` to TVP `att.AttendanceRecordTableType` using `AttendanceRecordTvpSchema` (`StudentId`, `EnrolmentNo`, `StudentName`, `Status` `NChar(1)`, `Remarks`), which must remain aligned with the SQL table type definition.
- Percentage inputs (`belowPercent`, `currentPercent`, `thresholdPercent`) are bound as `SqlDbType.Decimal` with precision `5` and scale `2`.
- Whitespace-only filter parameters are normalized to `null`, and attendance `Status` codes read from SQL are trimmed.

## Side Effects
- Reads and mutates attendance sessions, student attendance markings, alert cooldown logs, condonation requests, and biometric punch records in the `[att]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
