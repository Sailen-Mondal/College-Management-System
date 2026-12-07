# CMS.Web/Areas/Timetable

## Overview
ASP.NET MVC 5 Area package for Module 06 (Timetable and Substitutions). Registers the `Timetable` route namespace (`Timetable/{controller}/{action}/{id}`) and groups the Timetable BFF controller and workspace ViewModel.

## Interface
- `TimetableAreaRegistration.cs:TimetableAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Timetable"`, mapping `"Timetable_default"` to `CMS.Web.Areas.Timetable.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling weekly grids (section/faculty/room/lab-batch), A4 print views, PDF export, slot/room/entry upserts, and substitute assignments via `api/v1/timetable`.
- `./Models/EGM.md` - `TimetableWorkspaceViewModel` holding view-type/filter selections and Module 06 DTO lists.

## Invariants
- Route `"Timetable_default"` restricts controller resolution strictly to `CMS.Web.Areas.Timetable.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `TimetableAreaRegistration.RegisterArea` registers `"Timetable_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
