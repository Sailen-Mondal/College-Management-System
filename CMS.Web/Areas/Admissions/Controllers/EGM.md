# CMS.Web/Areas/Admissions/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 03 (Admissions). Exposes anonymous public application submission and status tracking actions alongside authenticated staff scrutiny, stage transition, and merit-list generation actions, delegating all business logic and persistence to `CMS.Api` (`api/v1/admissions`).

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` routing Admissions workspace requests.
- `HomeController.cs:HomeController.Index(string tab = "apply", long? cycleId = null, string trackNo = "", string trackMobile = "")` - `[AllowAnonymous, HttpGet]` loads active admission cycles, optional status tracking (`trackNo` + `trackMobile`), and staff scrutiny/analytics lists when authorized.
- `HomeController.cs:HomeController.SubmitApplication(SubmitApplicationRequest request)` - `[AllowAnonymous, HttpPost, ValidateAntiForgeryToken]` forwards public applicant submissions to `POST api/v1/admissions/apply`.
- `HomeController.cs:HomeController.TransitionStage(long applicationId, string toStatus, string remarks)` - `[HttpPost, ValidateAntiForgeryToken]` (inherits `[Authorize]`) posts stage transitions to `POST api/v1/admissions/applications/{applicationId}/stage`.
- `HomeController.cs:HomeController.GenerateMeritList(long cycleId)` - `[HttpPost, ValidateAntiForgeryToken]` (inherits `[Authorize]`) triggers merit-list generation at `POST api/v1/admissions/cycles/{cycleId}/merit-list`.

## Invariants
- Staff scrutiny views (`tab == "scrutiny"`) and staff list fetches (`/applications`, `/analytics`) require an authenticated user in `SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, or `ACCOUNTANT` roles; unauthorized requests to `tab == "scrutiny"` return `HttpUnauthorizedResult`.
- Public status tracking queries `api/v1/admissions/track` only when both `trackNo` and `trackMobile` are non-whitespace, URL-encoding both parameters.
- All state-changing POST actions require `[ValidateAntiForgeryToken]`.
- `GetApiAsync<T>` requires a 2xx HTTP response and `ApiEnvelope<T>.Success == true`; non-critical reads (`TryGetApiAsync`, `TryGetSingleAsync`) fall back to empty collections or `null`.

## Side Effects
- Performs outbound HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/admissions/*`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]` across redirects.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
