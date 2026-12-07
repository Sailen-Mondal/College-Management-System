# CMS.Web/Areas/Reports/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controllers for Module 14 (Reports, Audit Logs, NAAC MIS, and DPDP Compliance). `HomeController` restricts access to executive/registrar roles for the Audit Log Viewer (`FR-RPT-04`), while `MisController` exposes Executive KPIs, NAAC Excel/PDF exports, and DPDP consent/erasure workflows via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize(Roles = "SUPER_ADMIN,PRINCIPAL,REGISTRAR")]` MVC `Controller`:
  - `Index(string moduleCode = null, string entityName = null, string action = null, string fromUtc = null, string toUtc = null, string searchTerm = null, string correlationId = null, int pageNumber = 1, int pageSize = 25)` (`[HttpGet]`) validates UTC date filters, loads sidebar menu (`api/v1/auth/me/menu`), and fetches paged logs from `GET api/v1/audit/logs`.
- `MisController.cs:MisController` - `[Authorize]` MVC `Controller`:
  - `Index()` (`[HttpGet]`) concurrently fetches `kpis`, `naac`, `dpdp/consents`, and `dpdp/erasures` from `api/v1/reports/*`.
  - `RecordConsent(RecordDpdpConsentRequest request)` (`[HttpPost, ValidateAntiForgeryToken]`) posts to `POST api/v1/reports/dpdp/consents`.
  - `ExecuteErasure(ExecuteDpdpErasureRequest request)` (`[HttpPost, ValidateAntiForgeryToken]`) posts to `POST api/v1/reports/dpdp/erasure`.
  - `ExportNaacExcel()` (`[HttpGet]`) streams `cms-naac-summary.xlsx` from `GET api/v1/reports/naac/export-excel`.
  - `ExportNaacPdf()` (`[HttpGet]`) streams `cms-naac-summary.pdf` from `GET api/v1/reports/naac/export-pdf`.

## Invariants
- `HomeController` enforces role authorization (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`), clamps `pageNumber >= 1` and `pageSize` to `[1..200]` (default `25`), validates `fromUtc`/`toUtc` (`yyyy-MM-dd` or ISO timestamp) with `parsedTo >= parsedFrom`, and URL-encodes all filter parameters.
- `MisController` requires `[Authorize]` and `[ValidateAntiForgeryToken]` on DPDP POST actions, treats `dpdp/erasures` as best-effort (`TryGetApiAsync`), and redirects with `TempData["ErrorMessage"]` when NAAC exports return non-success HTTP status codes.

## Side Effects
- Executes HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/audit/logs`, `api/v1/auth/me/menu`, and `api/v1/reports/*`.
- Mutates `ViewBag.SidebarMenu` (`HomeController`) and `TempData["StatusMessage"]`/`TempData["ErrorMessage"]` (`MisController`).
- Streams `.xlsx` and `.pdf` binary responses on NAAC export actions.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
