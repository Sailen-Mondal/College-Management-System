# CMS.Web/Areas/Library/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 10 (Library Management). Supports OPAC book search, catalog and physical copy upserts, loan issue/return/renew workflows, reservations, fine waivers/payments, and Excel catalog export via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Library operations.
- `HomeController.cs:HomeController.Index(string tab = "opac", string searchTerm = "")` - `[HttpGet]` loads books (filtered by `searchTerm`), copies, borrowing policies, members, loans, reservations, and fines.
- `HomeController.cs:HomeController.SaveBook(UpsertBookRequest request)` and `SaveCopy(UpsertBookCopyRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` save catalog titles and barcode copies.
- `HomeController.cs:HomeController.IssueLoan(IssueBookRequest request)`, `ReturnLoan(long loanId, bool isLost = false)`, and `RenewLoan(long loanId)` - `[HttpPost, ValidateAntiForgeryToken]` execute circulation workflows.
- `HomeController.cs:HomeController.ReserveBook(CreateReservationRequest request)` and `CancelReservation(long reservationId)` - `[HttpPost, ValidateAntiForgeryToken]` create or cancel reservations.
- `HomeController.cs:HomeController.UpdateFineStatus(long fineId, string fineStatus, string waiveReason)` - `[HttpPost, ValidateAntiForgeryToken]` updates fine status (`POST api/v1/library/fines/{fineId}/status`).
- `HomeController.cs:HomeController.ExportCatalogueExcel(string searchTerm = "")` - `[HttpGet]` streams `cms-library-catalogue.xlsx`.

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on all 8 POST actions.
- `searchTerm` is trimmed and URL-encoded via `HttpUtility.UrlEncode` before calling `books` or `books/export`.
- Catalog, copies, and policies are required reads (`GetApiAsync`); members, loans, reservations, and fines use best-effort `TryGetApiAsync`.
- `ExportCatalogueExcel` redirects to `Index(tab = "opac")` with `TempData["ErrorMessage"]` when `CMS.Api` returns a non-success HTTP status.

## Side Effects
- Executes HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/library/*`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams `.xlsx` binary responses on `ExportCatalogueExcel`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
