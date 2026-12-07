# CMS.Web/Areas/Fees

## Overview
ASP.NET MVC 5 Area package for Module 09 (Fees and Finance). Registers the `Fees` route namespace (`Fees/{controller}/{action}/{id}`) and groups the Fees BFF controller and workspace ViewModel.

## Interface
- `FeesAreaRegistration.cs:FeesAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Fees"`, mapping `"Fees_default"` to `CMS.Web.Areas.Fees.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling demand generation, payment recording, cheque clearance, concession reviews, PDF receipts, outstanding Excel export, and Tally XML export via `api/v1/fees`.
- `./Models/EGM.md` - `FeeWorkspaceViewModel` holding active tab state and Module 09 DTO lists.

## Invariants
- Route `"Fees_default"` restricts controller resolution strictly to `CMS.Web.Areas.Fees.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `FeesAreaRegistration.RegisterArea` registers `"Fees_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
