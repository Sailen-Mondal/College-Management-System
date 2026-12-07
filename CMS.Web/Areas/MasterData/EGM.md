# CMS.Web/Areas/MasterData

## Overview
ASP.NET MVC 5 Area package for Module 02 (Master Data and Configuration). Registers the `MasterData` route namespace (`MasterData/{controller}/{action}/{id}`) and groups the Master Data BFF controller and workspace ViewModel.

## Interface
- `MasterDataAreaRegistration.cs:MasterDataAreaRegistration` - `AreaRegistration` subclass with `AreaName => "MasterData"`, mapping `"MasterData_default"` to `CMS.Web.Areas.MasterData.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling academic year CRUD/state transitions, department/program/course/section/regulation/fee-head/holiday/institution upserts, and Excel template/export/import workflows via `api/v1/master-data`.
- `./Models/EGM.md` - `MasterDataWorkspaceViewModel` holding institution profile, reference lists, and bulk import summary state.

## Invariants
- Route `"MasterData_default"` restricts controller resolution strictly to `CMS.Web.Areas.MasterData.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `MasterDataAreaRegistration.RegisterArea` registers `"MasterData_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
