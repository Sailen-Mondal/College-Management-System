# CMS.Web/Areas/Communication

## Overview
ASP.NET MVC 5 Area package for Module 12 (Communication and Outbox). Registers the `Communication` route namespace (`Communication/{controller}/{action}/{id}`) and groups the Communication Hub BFF controller and workspace ViewModel.

## Interface
- `CommunicationAreaRegistration.cs:CommunicationAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Communication"`, mapping `"Communication_default"` to `CMS.Web.Areas.Communication.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - `HomeController` managing notices, in-app notifications, academic events, helpdesk tickets, outbox draining/retries, templates, and SMS sandbox inspection via `api/v1/communication`.
- `./Models/EGM.md` - `CommunicationWorkspaceViewModel` holding capability flags, active tab/filter state, and Module 12 DTO collections.

## Invariants
- Route `"Communication_default"` restricts controller resolution strictly to `CMS.Web.Areas.Communication.Controllers`.
- All controller actions require `[Authorize]`, and all POST actions enforce `[ValidateAntiForgeryToken]`.

## Side Effects
- `CommunicationAreaRegistration.RegisterArea` registers `"Communication_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
