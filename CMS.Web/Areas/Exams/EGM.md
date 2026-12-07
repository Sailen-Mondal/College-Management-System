# CMS.Web/Areas/Exams

## Overview
ASP.NET MVC 5 Area package for Module 08 (Examinations and Results). Registers the `Exams` route namespace (`Exams/{controller}/{action}/{id}`) and groups the Examinations BFF controller and workspace ViewModel.

## Interface
- `ExamsAreaRegistration.cs:ExamsAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Exams"`, mapping `"Exams_default"` to `CMS.Web.Areas.Exams.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling exam cycles, datesheets, hall ticket evaluation/PDFs, marks/results processing/publishing, and grade card PDFs via `api/v1/exams`.
- `./Models/EGM.md` - `ExamWorkspaceViewModel` holding exam cycle selection, analytics, and Module 08 DTO lists.

## Invariants
- Route `"Exams_default"` restricts controller resolution strictly to `CMS.Web.Areas.Exams.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `ExamsAreaRegistration.RegisterArea` registers `"Exams_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
