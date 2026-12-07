# CMS.Web/Areas/Attendance/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 07 (Attendance). Coordinates roll-call roster loading, class attendance capture, shortage alerts, daily absentees, condonation review, exam eligibility summaries, biometric CSV import, and monthly Excel register export against `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Attendance operations.
- `HomeController.cs:HomeController.Index(string tab = "rollcall", long? academicYearId = null, long? timetableEntryId = null, DateTime? attendanceDate = null)` - `[HttpGet]` aggregates academic years, timetable entries, sessions, shortages, daily absentees, exam eligibility, condonations, biometric logs, and section/lab-batch roster.
- `HomeController.cs:HomeController.CaptureAttendance(long timetableEntryId, DateTime attendanceDate, bool isHodOverride, string overrideReason, List<StudentAttendanceMarkInput> markings, long? academicYearId)` - `[HttpPost, ValidateAntiForgeryToken]` posts roll-call markings to `POST api/v1/attendance/capture`.
- `HomeController.cs:HomeController.ReviewCondonation(long condonationRequestId, string status, string reviewerRemarks, long? academicYearId)` - `[HttpPost, ValidateAntiForgeryToken]` posts condonation approval/rejection to `POST api/v1/attendance/condonations/{condonationRequestId}/review`.
- `HomeController.cs:HomeController.ImportBiometricCsv(HttpPostedFileBase file, long? academicYearId)` - `[HttpPost, ValidateAntiForgeryToken]` forwards multipart CSV uploads to `POST api/v1/attendance/biometric/import-csv`.
- `HomeController.cs:HomeController.ExportMonthlyExcel(long academicYearId, int yearNumber, int monthNumber)` - `[HttpGet]` streams the monthly register `.xlsx` file from `GET api/v1/attendance/monthly-register/export`.

## Invariants
- All actions require an authenticated MVC principal (`[Authorize]`), and all POST actions enforce `[ValidateAntiForgeryToken]`.
- `Index` normalizes `tab` to lowercase (default `"rollcall"`), defaults `SelectedDate` to `DateTime.UtcNow.Date`, and defaults `SelectedAcademicYearId` to `IsCurrentDefault` or the first academic year.
- Roster and exam-eligibility endpoints are queried only when `yearId > 0`; roster also requires a matching `SelectedTimetableEntryId` and URL-encodes `LabBatchCode`.
- `ImportBiometricCsv` rejects `null` or zero-byte (`ContentLength <= 0`) files before calling `CMS.Api`.

## Side Effects
- Performs HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/attendance/*`, `api/v1/master-data/academic-years`, and `api/v1/timetable/entries`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams downloadable `.xlsx` binary responses on `ExportMonthlyExcel`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
