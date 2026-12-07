# CMS.Web/Areas/Portal

## Overview
ASP.NET MVC 5 Area package for Module 13 (Student and Parent Portal). Registers the `Portal` route namespace (`Portal/{controller}/{action}/{id}`) and groups the Portal BFF controller and workspace ViewModel.

## Interface
- `PortalAreaRegistration.cs:PortalAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Portal"`, mapping `"Portal_default"` to `CMS.Web.Areas.Portal.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling student/parent dashboard loading, profile correction requests, and self-service Bonafide PDF downloads via `api/v1/portal` and `api/v1/students/certificates/issue`.
- `./Models/EGM.md` - `PortalWorkspaceViewModel` holding selected student ID, status/error messages, and `StudentPortalDashboardDto`.

## Invariants
- Route `"Portal_default"` restricts controller resolution strictly to `CMS.Web.Areas.Portal.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `PortalAreaRegistration.RegisterArea` registers `"Portal_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
