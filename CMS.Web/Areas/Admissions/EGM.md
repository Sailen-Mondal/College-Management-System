# CMS.Web/Areas/Admissions

## Overview
ASP.NET MVC 5 Area package for Module 03 (Admissions). Registers the `Admissions` route namespace (`Admissions/{controller}/{action}/{id}`) and groups the Admissions BFF controllers and workspace ViewModels.

## Interface
- `AdmissionsAreaRegistration.cs:AdmissionsAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Admissions"`, mapping `"Admissions_default"` to `CMS.Web.Areas.Admissions.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling anonymous application submission/tracking and staff scrutiny/merit-list workflows via `api/v1/admissions`.
- `./Models/EGM.md` - `AdmissionsWorkspaceViewModel` encapsulating cycle, application, tracking, and analytics state.

## Invariants
- Route `"Admissions_default"` restricts controller resolution strictly to `CMS.Web.Areas.Admissions.Controllers`.
- Public application/tracking routes allow anonymous access while scrutiny tabs and stage/merit mutations enforce authentication and role/anti-forgery checks.

## Side Effects
- `AdmissionsAreaRegistration.RegisterArea` registers `"Admissions_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
