# CMS.Web/Areas/Faculty

## Overview
ASP.NET MVC 5 Area package for Module 05 (Faculty and Staff Management). Registers the `Faculty` route namespace (`Faculty/{controller}/{action}/{id}`) and groups the Faculty BFF controller and workspace ViewModel.

## Interface
- `FacultyAreaRegistration.cs:FacultyAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Faculty"`, mapping `"Faculty_default"` with default `{ controller = "Home", action = "Index", id = UrlParameter.Optional }` to `CMS.Web.Areas.Faculty.Controllers`.
- `./Controllers/EGM.md` - `HomeController` handling faculty profiles, subject allocations, leave workflows, workload, payroll Excel exports, and student feedback via `api/v1/faculty`.
- `./Models/EGM.md` - `FacultyWorkspaceViewModel` holding filter/payroll period selections and Module 05 DTO lists.

## Invariants
- Route `"Faculty_default"` restricts controller resolution strictly to `CMS.Web.Areas.Faculty.Controllers` and defaults `{ controller = "Home", action = "Index" }` so `/Faculty` resolves to `HomeController.Index`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `FacultyAreaRegistration.RegisterArea` registers `"Faculty_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
