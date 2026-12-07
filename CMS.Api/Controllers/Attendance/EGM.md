# Attendance Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 07 Attendance, exposing section rosters, session retrieval, period attendance capture, percentage/shortage reporting, daily absentees, monthly register Excel export, exam eligibility checks, condonation workflows, and biometric punch/CSV imports.

## Interface
- `[AttendanceController.cs:AttendanceController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/attendance")]`; constructor `AttendanceController(IAttendanceService service, IServiceProvider serviceProvider)`.
- `[AttendanceController.cs:ListRoster]` - `[HttpGet("roster")]`; lists student roster for a section.
- `[AttendanceController.cs:ListSessions]` - `[HttpGet("sessions")]`; lists attendance sessions.
- `[AttendanceController.cs:GetSessionDetail]` - `[HttpGet("sessions/{sessionId:long}")]`; returns attendance session detail.
- `[AttendanceController.cs:CaptureAttendance]` - `[HttpPost("capture")]`; captures or updates period attendance markings.
- `[AttendanceController.cs:ListPercentages]` - `[HttpGet("percentages")]`; lists student attendance percentages.
- `[AttendanceController.cs:ListShortage]` - `[HttpGet("shortage")]`; lists students below shortage threshold.
- `[AttendanceController.cs:ListDailyAbsentees]` - `[HttpGet("daily-absentees")]`; lists absentees for a date.
- `[AttendanceController.cs:ListMonthlyRegister]` - `[HttpGet("monthly-register")]`; returns monthly attendance register data.
- `[AttendanceController.cs:ExportMonthlyRegister]` - `[HttpGet("monthly-register/export")]`; downloads monthly attendance register as `.xlsx`.
- `[AttendanceController.cs:GetExamEligibility]` - `[HttpGet("exam-eligibility")]`; computes exam eligibility summary.
- `[AttendanceController.cs:ListCondonations]` - `[HttpGet("condonations")]`; lists attendance condonation requests.
- `[AttendanceController.cs:CreateCondonation]` - `[HttpPost("condonations")]`; submits a condonation request.
- `[AttendanceController.cs:ReviewCondonation]` - `[HttpPost("condonations/{condonationRequestId:long}/review")]`; approves or rejects a condonation request.
- `[AttendanceController.cs:ImportBiometricPunches]` - `[HttpPost("biometric/import")]`; imports a batch of biometric punch records.
- `[AttendanceController.cs:ImportBiometricCsv]` - `[HttpPost("biometric/import-csv")]`; imports biometric punches from an uploaded CSV file.
- `[AttendanceController.cs:ListBiometricLogs]` - `[HttpGet("biometric/logs")]`; lists biometric punch logs.
- `[AttendanceValidators.cs:CapturePeriodAttendanceValidator]` - `AbstractValidator<CapturePeriodAttendanceRequest>` validating `TimetableEntryId > 0`, non-empty `Markings`, and per-item `StudentId > 0`, `EnrolmentNo` (max 32), `StudentName` (max 150), and `Status` in `AttendanceConstants.ValidStatuses`.
- `[AttendanceValidators.cs:CreateCondonationValidator]` - `AbstractValidator<CreateCondonationRequest>` validating `AcademicYearId > 0`, `SemesterNumber` (1..12), `StudentId > 0`, `EnrolmentNo` (max 32), `StudentName` (max 150), `CurrentPercent` (0..100), and `Reason` (non-empty, max 400).
- `[AttendanceValidators.cs:ReviewCondonationValidator]` - `AbstractValidator<ReviewCondonationRequest>` validating `Status` (`"Approved"` or `"Rejected"`, case-insensitive) and `ReviewerRemarks` (max 300).
- `[AttendanceValidators.cs:BiometricBatchImportValidator]` - `AbstractValidator<BiometricBatchImportRequest>` validating non-empty `Punches` and per-punch `EmployeeCode` (max 32), `DeviceId` (max 64), and `Direction` in `AttendanceConstants.BiometricDirections`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` protects every endpoint.
- `ListShortage` defaults `thresholdPercent` to `AttendanceConstants.DefaultShortageThresholdPercent`; `ListDailyAbsentees` defaults `attendanceDate` to `DateTime.UtcNow.Date`; `ListBiometricLogs` defaults `maxRows` to `100`.
- `CaptureAttendance` and `ReviewCondonation` catch `InvalidOperationException` and return HTTP 409 Conflict (`"Edit Window Expired"` / `"Condonation Review Conflict"`) via `ApiEnvelope<T>.Fail`.
- `ImportBiometricCsv` requires `file != null`, `file.Length > 0`, and `file.Length <= 2 * 1024 * 1024` (2 MB), throwing `ArgumentException` otherwise.
- `CaptureAttendance`, `CreateCondonation`, `ReviewCondonation`, and `ImportBiometricPunches` resolve optional `IValidator<T>` via `IServiceProvider` and invoke `ValidateAndThrowAsync`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates all attendance, condonation, eligibility, and biometric operations to `IAttendanceService`.
- `ExportMonthlyRegister` returns an Excel file response (`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet`, `cms-attendance-register-{yearNumber}-{monthNumber:00}.xlsx`).
- `ImportBiometricCsv` opens and disposes a read stream on the uploaded `IFormFile`.
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
