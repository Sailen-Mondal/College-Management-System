# Attendance (`CMS.Business/Attendance`)

## Overview
Implements Module 07 (Attendance and Biometric) configuration, interfaces, and business service logic for section roster retrieval, period roll-call capture against active timetable entries, HOD/Principal edit-window override enforcement, student attendance percentages and exam eligibility reporting, daily absentee lists, monthly attendance registers with Excel export, condonation workflows, low-attendance alert hysteresis, and biometric punch/CSV ingestion with debounce.

## Interface
- `[AttendanceOptions.cs:AttendanceOptions]`: Sealed options POCO (`SectionName = "Attendance"`) defining `EditWindowHours` (`24`), `ShortageThresholdPercent` (`75.00m`), `AlertCooldownHours` (`168`), and `BiometricDebounceSeconds` (`60`).
- `[IAttendanceService.cs:IAttendanceEligibilityReader]`: Cross-module read contract exposing `GetExamEligibilitySummaryAsync`.
- `[IAttendanceService.cs:IAttendanceService]`: Full service contract extending `IAttendanceEligibilityReader` (`ListRosterBySectionAsync`, `ListSessionsAsync`, `GetSessionDetailAsync`, `CapturePeriodAttendanceAsync`, `ListStudentPercentagesAsync`, `ListDailyAbsenteesAsync`, `ListMonthlyRegisterAsync`, `ExportMonthlyRegisterExcelAsync`, `ListCondonationsAsync`, `CreateCondonationAsync`, `ReviewCondonationAsync`, `ImportBiometricPunchesAsync`, `ImportBiometricCsvAsync`, `ListBiometricPunchesAsync`).
- `[AttendanceService.cs:AttendanceService]`: Sealed implementation of `IAttendanceService` taking `IAttendanceRepository`, `ITimetableRepository`, `IExcelExporter`, and optional `ICurrentUserContext`, `IAuditService`, `INotificationDispatcher`, and `IOptions<AttendanceOptions>`.
- Subdirectories: None.

## Invariants
- `[AttendanceService.cs:AttendanceService]`: Throws `ArgumentNullException` if `repository`, `timetableRepository`, or `excelExporter` is null.
- `[AttendanceService.cs:EnsureStaffReader]`, `[AttendanceService.cs:EnsureAttendanceMarker]`, `[AttendanceService.cs:EnsureAdminStaff]`: When authenticated, enforce role access across read, roll-call capture (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `HOD`, `FACULTY`), and biometric import (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `HOD`).
- `[AttendanceService.cs:IsFacultyOnly]`, `[AttendanceService.cs:IsHodOnly]`: Restrict `FACULTY` callers to their own `FacultyId` and `HOD` callers to their own `DepartmentId` when viewing/capturing sessions.
- `[AttendanceService.cs:EnforceStudentOrWardScope]`: Restricts authenticated `STUDENT` callers to their own `StudentId` and `PARENT` callers to `WardStudentIds` across percentages, exam eligibility, and condonations.
- `[AttendanceService.cs:CapturePeriodAttendanceAsync]`: Requires active `TimetableEntryId`, non-empty unique student markings, valid `Status` in `AttendanceConstants.ValidStatuses` (`P`, `A`, `L`, `O`), and HOD/Principal/Admin override (`IsHodOverride == true` plus non-whitespace `OverrideReason`) when an existing session is locked or past `EditWindowExpiresAtUtc`.
- `[AttendanceService.cs:ListMonthlyRegisterAsync]`: Enforces `2000 <= yearNumber <= 2100` and `1 <= monthNumber <= 12`.
- `[AttendanceService.cs:CreateCondonationAsync]` / `[AttendanceService.cs:ReviewCondonationAsync]`: Validates `0 <= CurrentPercent <= 100`, restricts student callers to own `StudentId`, requires `Approved`/`Rejected` review status and override authority, and throws `InvalidOperationException` if zero rows are updated.
- `[AttendanceService.cs:ImportBiometricPunchesAsync]` / `[AttendanceService.cs:ImportBiometricCsvAsync]`: Validates non-empty punches, `BiometricDirections`, and `>= 3` CSV columns with UTC-parseable timestamps; orders punches chronologically by `PunchTimeUtc`.
- Options fallbacks: Non-positive option values fall back to `24` hours edit window, `75.00m` shortage threshold, `168` hours alert cooldown, and `60` seconds biometric debounce.

## Side Effects
- Database reads/writes through `IAttendanceRepository` and `ITimetableRepository.GetEntryByIdAsync`.
- In-memory Excel file generation via `IExcelExporter.Export` in `ExportMonthlyRegisterExcelAsync`.
- Audit trail writes via optional `IAuditService.WriteAsync` on attendance capture/override (`att.AttendanceSessions`), condonation creation, and condonation review (`att.CondonationRequests`).
- Cooldown-gated low-attendance alert tracking (`TryRecordAlertWithCooldownAsync`) and outbox notifications via optional `INotificationDispatcher.EnqueueAsync` (`JobType = "ATT_LOW_ATTENDANCE_ALERT"`, `Channel = "SMS"` or `"EMAIL"`, DLT template `"DLT-TMPL-ATT-75"`) triggered after attendance capture.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
