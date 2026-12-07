# CMS.Web/Areas/Attendance

## Overview
ASP.NET MVC 5 Area package for Module 07 (Attendance). Registers the `Attendance` route namespace (`Attendance/{controller}/{action}/{id}`) and groups the Attendance BFF controller and workspace ViewModel.

## Interface
- `AttendanceAreaRegistration.cs:AttendanceAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Attendance"`, mapping `"Attendance_default"` to `CMS.Web.Areas.Attendance.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling roll-call capture, shortage alerts, condonation review, biometric CSV import, and monthly Excel register export via `api/v1/attendance`.
- `./Models/EGM.md` - `AttendanceWorkspaceViewModel` encapsulating selected academic year/timetable/date filters and Module 07 DTO collections.

## Invariants
- Route `"Attendance_default"` restricts controller resolution strictly to `CMS.Web.Areas.Attendance.Controllers`.
- All controller actions require an authenticated MVC user (`[Authorize]`), and POST actions require `[ValidateAntiForgeryToken]`.

## Side Effects
- `AttendanceAreaRegistration.RegisterArea` registers `"Attendance_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
