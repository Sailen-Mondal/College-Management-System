# CMS.Database/att/StoredProcedures

## Overview
Implements stored procedures for the attendance (`att`) schema, covering section roster queries, atomic TVP attendance capture, session and marking retrieval, student percentage and monthly register reporting, exam eligibility classification, condonation workflows, 168-hour alert cooldown gating, and debounced biometric punch ingestion.

## Interface
- `[usp_ATT_Roster_ListBySection.sql:att.usp_ATT_Roster_ListBySection]`: Params `@AcademicYearId`, `@SectionId`, `@LabBatchCode = NULL`; returns active `StudentRosters` rows.
- `[usp_ATT_Session_SaveMarkings.sql:att.usp_ATT_Session_SaveMarkings]`: Params `@TimetableEntryId`, `@AttendanceDate`, `@EditWindowExpiresAtUtc`, `@ActorUserId = NULL`, `@IsOverride = 0`, `@OverrideReason = NULL`, `@Records` (`att.AttendanceRecordTableType READONLY`); upserts `AttendanceSessions`, merges `AttendanceRecords`, and returns `SessionId`.
- `[usp_ATT_Session_GetById.sql:att.usp_ATT_Session_GetById]`: Params `@SessionId`; returns session header joined with section, program, course, faculty, and period slot details.
- `[usp_ATT_Session_List.sql:att.usp_ATT_Session_List]`: Params `@AcademicYearId = NULL`, `@SectionId = NULL`, `@CourseId = NULL`, `@FacultyId = NULL`, `@FromDate = NULL`, `@ToDate = NULL`; returns sessions with P/A/L/O counts.
- `[usp_ATT_Session_ListRecords.sql:att.usp_ATT_Session_ListRecords]`: Params `@SessionId`; returns per-student markings ordered by `EnrolmentNo`.
- `[usp_ATT_StudentPercentage_List.sql:att.usp_ATT_StudentPercentage_List]`: Params `@AcademicYearId = NULL`, `@SectionId = NULL`, `@CourseId = NULL`, `@StudentId = NULL`, `@BelowPercent = NULL`; computes per-student per-subject `AttendancePercent`.
- `[usp_ATT_DailyAbsentees_List.sql:att.usp_ATT_DailyAbsentees_List]`: Params `@AttendanceDate`, `@AcademicYearId = NULL`, `@SectionId = NULL`, `@CourseId = NULL`; lists students marked `'A'` with `ParentMobile`.
- `[usp_ATT_MonthlyRegister_List.sql:att.usp_ATT_MonthlyRegister_List]`: Params `@AcademicYearId`, `@YearNumber`, `@MonthNumber`, `@SectionId = NULL`, `@CourseId = NULL`; aggregates monthly counts and `AttendancePercent`.
- `[usp_ATT_ExamEligibility_GetSummary.sql:att.usp_ATT_ExamEligibility_GetSummary]`: Params `@AcademicYearId`, `@SemesterNumber = NULL`, `@SectionId = NULL`, `@StudentId = NULL`; classifies students into `Eligible`, `CondonationApproved`, `Condonation`, or `Detained`.
- `[usp_ATT_Condonation_Create.sql:att.usp_ATT_Condonation_Create]`: Params `@AcademicYearId`, `@SemesterNumber`, `@StudentId`, `@EnrolmentNo`, `@StudentName`, `@CourseId = NULL`, `@CurrentPercent`, `@Reason`; inserts `Pending` request and returns `CondonationRequestId`.
- `[usp_ATT_Condonation_List.sql:att.usp_ATT_Condonation_List]`: Params `@AcademicYearId = NULL`, `@Status = NULL`, `@StudentId = NULL`; lists condonation requests.
- `[usp_ATT_Condonation_Review.sql:att.usp_ATT_Condonation_Review]`: Params `@CondonationRequestId`, `@Status`, `@ReviewedByUserId`, `@ReviewerRemarks = NULL`; reviews a `Pending` request and returns `UpdatedCount`.
- `[usp_ATT_Alert_TryRecordCooldown.sql:att.usp_ATT_Alert_TryRecordCooldown]`: Params `@AcademicYearId`, `@StudentId`, `@CourseId`, `@CurrentPercent`, `@ThresholdPercent = 75.00`, `@Channel = 'SMS'`, `@Recipient`, `@CooldownHours = 168`, `@OutboxJobId = NULL`; returns `ShouldDispatch` (`BIT`).
- `[usp_ATT_Biometric_InsertWithDebounce.sql:att.usp_ATT_Biometric_InsertWithDebounce]`: Params `@EmployeeCode`, `@DeviceId`, `@PunchTimeUtc`, `@Direction = 'IN'`, `@SourceFormat = 'CSV'`, `@DebounceSeconds = 60`; returns `WasInserted` (`BIT`).
- `[usp_ATT_Biometric_List.sql:att.usp_ATT_Biometric_List]`: Params `@EmployeeCode = NULL`, `@MaxRows = 100`; lists recent biometric punch logs.

## Invariants
- All 15 procedures enforce `SET NOCOUNT ON`; `usp_ATT_Session_SaveMarkings`, `usp_ATT_Condonation_Create`, `usp_ATT_Alert_TryRecordCooldown`, and `usp_ATT_Biometric_InsertWithDebounce` enforce `SET XACT_ABORT ON`.
- `usp_ATT_Session_SaveMarkings` requires an active `tt.TimetableEntries` row (`IsActive = 1`, else `THROW 50001`), locks `AttendanceSessions` with `WITH (UPDLOCK, HOLDLOCK)` inside `BEGIN TRAN / COMMIT TRAN`, updates override fields only when `@IsOverride = 1`, and merges `AttendanceRecords` atomically.
- `usp_ATT_Alert_TryRecordCooldown` normalizes `@CooldownHours < 1` or `NULL` to `168` and prevents duplicate dispatches within `CooldownUntilUtc > SYSUTCDATETIME()` using `WITH (UPDLOCK, HOLDLOCK)`.
- `usp_ATT_Biometric_InsertWithDebounce` normalizes `@DebounceSeconds < 1` or `NULL` to `60` and suppresses duplicate punches within `+/- @DebounceSeconds` using `WITH (UPDLOCK, HOLDLOCK)`.
- `usp_ATT_Condonation_Create` forces `Status = 'Pending'`; `usp_ATT_Condonation_Review` enforces `WHERE Status = 'Pending'`.
- Attendance percentage calculations use `(P + O) * 100.0 / NULLIF(TotalClasses, 0)` rounded to 2 decimals; `ExamEligibility` maps `>= 75.00` to `Eligible` and `65.00..74.99` with an `Approved` condonation request to `CondonationApproved`.

## Side Effects
- `usp_ATT_Session_SaveMarkings`: INSERT or UPDATE on `att.AttendanceSessions` and MERGE on `att.AttendanceRecords`.
- `usp_ATT_Condonation_Create`: INSERT into `att.CondonationRequests`.
- `usp_ATT_Condonation_Review`: UPDATE on `att.CondonationRequests`.
- `usp_ATT_Alert_TryRecordCooldown`: conditional INSERT into `att.AttendanceThresholdAlerts`.
- `usp_ATT_Biometric_InsertWithDebounce`: conditional INSERT into `att.BiometricPunchLogs`.
- Read-only SELECT only: `usp_ATT_Roster_ListBySection`, `usp_ATT_Session_GetById`, `usp_ATT_Session_List`, `usp_ATT_Session_ListRecords`, `usp_ATT_StudentPercentage_List`, `usp_ATT_DailyAbsentees_List`, `usp_ATT_MonthlyRegister_List`, `usp_ATT_ExamEligibility_GetSummary`, `usp_ATT_Condonation_List`, `usp_ATT_Biometric_List`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
