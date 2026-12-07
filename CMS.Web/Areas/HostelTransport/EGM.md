# CMS.Web/Areas/HostelTransport

## Overview
ASP.NET MVC 5 Area package for Module 11 (Hostel and Transport). Registers the `HostelTransport` route namespace (`HostelTransport/{controller}/{action}/{id}`) and groups the Hostel/Transport BFF controller and workspace ViewModel.

## Interface
- `HostelTransportAreaRegistration.cs:HostelTransportAreaRegistration` - `AreaRegistration` subclass with `AreaName => "HostelTransport"`, mapping `"HostelTransport_default"` to `CMS.Web.Areas.HostelTransport.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` handling hostel bed allocations/vacating, monthly charge generation, and transport pass assignments via `api/v1/hostel-transport`.
- `./Models/EGM.md` - `HostelTransportWorkspaceViewModel` holding academic year selection and Module 11 DTO lists.

## Invariants
- Route `"HostelTransport_default"` restricts controller resolution strictly to `CMS.Web.Areas.HostelTransport.Controllers`.
- All controller actions require `[Authorize]`, and POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `HostelTransportAreaRegistration.RegisterArea` registers `"HostelTransport_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
