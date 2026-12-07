# CMS.Web/Areas/Library

## Overview
ASP.NET MVC 5 Area package for Module 10 (Library Management). Registers the `Library` route namespace (`Library/{controller}/{action}/{id}`) and groups the Library BFF controller and workspace ViewModel.

## Interface
- `LibraryAreaRegistration.cs:LibraryAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Library"`, mapping `"Library_default"` to `CMS.Web.Areas.Library.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling OPAC search, catalog/copy upserts, loan issue/return/renew, reservations, fine status updates, and Excel export via `api/v1/library`.
- `./Models/EGM.md` - `LibraryWorkspaceViewModel` holding search/tab state and Module 10 DTO lists.

## Invariants
- Route `"Library_default"` restricts controller resolution strictly to `CMS.Web.Areas.Library.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `LibraryAreaRegistration.RegisterArea` registers `"Library_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
