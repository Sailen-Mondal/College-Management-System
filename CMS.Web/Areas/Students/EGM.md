# CMS.Web/Areas/Students

## Overview
ASP.NET MVC 5 Area package for Module 04 (Student Information System). Registers the `Students` route namespace (`Students/{controller}/{action}/{id}`) and groups the Students SIS BFF controller and workspace ViewModel.

## Interface
- `StudentsAreaRegistration.cs:StudentsAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Students"`, mapping `"Students_default"` to `CMS.Web.Areas.Students.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling student directory search, Student 360 views, profile upserts, bulk promotion, certificate PDF issuance, and Excel directory export via `api/v1/students`.
- `./Models/EGM.md` - `StudentsWorkspaceViewModel` holding search/selection state, Student 360 profile, and certificate/lookup DTO lists.

## Invariants
- Route `"Students_default"` restricts controller resolution strictly to `CMS.Web.Areas.Students.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `StudentsAreaRegistration.RegisterArea` registers `"Students_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
