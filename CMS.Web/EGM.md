# CMS.Web

## Overview
ASP.NET MVC 5 (`.NET Framework 4.8`) thin Backend-for-Frontend (BFF) presentation layer for the College Management System. Maintains zero direct database connectivity, holds JWT access/refresh tokens strictly server-side in `InMemoryTokenVault` behind an `HttpOnly` OWIN `CMS.Session` cookie, and delegates all domain logic, RBAC, and persistence to `CMS.Api` (`api/v1/*`) across 14 modular MVC Areas.

## Interface
- `Global.asax.cs:MvcApplication` - `HttpApplication` entry point configuring TLS 1.2, `ServicePointManager` pooling, `AntiForgeryConfig.UniqueClaimTypeIdentifier` (`SecurityConstants.OwinSessionIdClaim`), MVC header suppression, and area/filter/route/bundle registration.
- `./App_Start/EGM.md` - Startup bundle, filter, root route, and OWIN `CMS.Session` cookie authentication configuration.
- `./Areas/EGM.md` - All 14 functional MVC 5 Area slices (`Admissions`, `Attendance`, `Auth`, `Communication`, `Exams`, `Faculty`, `Fees`, `HostelTransport`, `Library`, `MasterData`, `Portal`, `Reports`, `Students`, `Timetable`).
- `./Controllers/EGM.md` - Root `HomeController` (dashboard + keepalive) and anonymous `ErrorController` (`403`/`404`/`500`).
- `./Infrastructure/EGM.md` - `CmsApiClientFactory`, `ITokenVault`, `InMemoryTokenVault`, and `SingleFlightTokenDelegatingHandler` for correlation ID propagation and single-flight JWT refresh.
- `./Models/EGM.md` - Root `HomeDashboardViewModel` and `ModuleReadinessItem`.
- `./Properties/EGM.md` - Assembly metadata and `[assembly: OwinStartup(typeof(CMS.Web.Startup))]` attribute.
- `./Scripts/EGM.md` - `window.CMS.Shell` client-side UI shell (`cms-shell.js`) for Liquid Glass budgeting, reduced-transparency fallback, command palette, form draft recovery, and session countdown.

## Invariants
- Zero direct database access: `CMS.Web` must never reference `Microsoft.Data.SqlClient` or query SQL Server directly; all data flows over `CmsApiClientFactory.Instance` to `CMS.Api`.
- Server-side token custody: OWIN cookies store only `cms_sid` (`SecurityConstants.OwinSessionIdClaim`) and identity/role claims; `AntiForgeryConfig.UniqueClaimTypeIdentifier` must remain aligned to `SecurityConstants.OwinSessionIdClaim`.
- `MvcApplication.Application_Start` configures TLS 1.2, `ServicePointManager` defaults, and `CmsApiClientFactory.ConfigureServicePoint()` before registering areas, filters, routes, and unminified bundles.
- All state-changing MVC POST actions across Areas enforce `[ValidateAntiForgeryToken]`, and protected Areas enforce `[Authorize]` (with role restrictions on `Auth/Home` and `Reports/Home`).

## Side Effects
- `MvcApplication.Application_Start` mutates global `ServicePointManager` settings (`SecurityProtocol`, `DefaultConnectionLimit = 64`, `DnsRefreshTimeout = 120000`), `AntiForgeryConfig`, `MvcHandler.DisableMvcResponseHeader`, and MVC registration tables (`AreaTable`, `GlobalFilters`, `RouteTable`, `BundleTable`).
- Issues outbound HTTPS/HTTP calls to `CMS.Api` (`api/v1/*`, `health/live`) and manages in-memory OWIN/token vault state and browser cookies/storage.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
