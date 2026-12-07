# CMS.Web/Controllers

## Overview
Root ASP.NET MVC 5 controllers outside functional Areas. Provides anonymous HTTP error views (`ErrorController`) and the landing module-readiness dashboard plus session keep-alive endpoint (`HomeController`).

## Interface
- `ErrorController.cs:ErrorController` - `[AllowAnonymous]` controller with `[HttpGet] Forbidden()`, `[HttpGet] NotFound()`, and `[HttpGet] ServerError()`.
- `HomeController.cs:HomeController` - Root controller with `[HttpGet, AllowAnonymous] Task<ActionResult> Index()` and `[HttpGet, AllowAnonymous] JsonResult KeepAlive()`.

## Invariants
- All `ErrorController` actions allow anonymous access, accept HTTP GET only, set matching status codes (`403`, `404`, `500`), set `Response.TrySkipIisCustomErrors = true`, and safely extract the correlation ID even if `HttpContext` is null.
- `HomeController.Index` checks `CMS.Api` liveness (`health/live`) with a 2-second timeout and catches all exceptions, falling back to `ApiConnected = false`.
- `HomeController.KeepAlive` explicitly uses `JsonRequestBehavior.AllowGet` for GET session-extension pings from `cms-shell.js`.

## Side Effects
- `HomeController.Index` performs an outbound HTTP GET `health/live` via `CmsApiClientFactory.Instance` and builds the 14-module `HomeDashboardViewModel`.
- `ErrorController` mutates `Response.StatusCode`, `Response.TrySkipIisCustomErrors`, and `ViewBag.CorrelationId`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
