# CMS.Web/Areas/Fees/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 09 (Fees and Finance). Handles term fee demand generation, payment recording, cheque clearance status updates, concession approvals, PDF fee receipt downloads, outstanding Excel export, and Tally XML export via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Fees operations.
- `HomeController.cs:HomeController.Index(string tab = "demands")` - `[HttpGet]` loads academic years, active programs, fee structures, demands, payments, and concessions.
- `HomeController.cs:HomeController.GenerateDemands(GenerateTermDemandsRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` generates term demands at `POST api/v1/fees/demands/generate`.
- `HomeController.cs:HomeController.RecordPayment(RecordFeePaymentRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` records fee payments at `POST api/v1/fees/payments`.
- `HomeController.cs:HomeController.UpdateChequeStatus(long paymentId, string clearanceStatus)` - `[HttpPost, ValidateAntiForgeryToken]` updates cheque clearance at `POST api/v1/fees/payments/{paymentId}/cheque-status`.
- `HomeController.cs:HomeController.ReviewConcession(long concessionId, string status)` - `[HttpPost, ValidateAntiForgeryToken]` submits concession decisions at `POST api/v1/fees/concessions/{concessionId}/review`.
- `HomeController.cs:HomeController.DownloadReceiptPdf(long paymentId)` - `[HttpGet]` streams `cms-fee-receipt-{paymentId}.pdf` (`application/pdf`).
- `HomeController.cs:HomeController.ExportOutstandingExcel()` - `[HttpGet]` streams `cms-fee-outstanding.xlsx`.
- `HomeController.cs:HomeController.ExportTallyXml()` - `[HttpGet]` streams `cms-tally-vouchers.xml` (`application/xml`).

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on all POST mutations.
- `Index` normalizes `tab` to lowercase (default `"demands"`), requires `demands` and `payments` via `GetApiAsync`, and treats master-data/structures/concessions as best-effort via `TryGetApiAsync`.
- File export/download actions redirect to `Index` with `TempData["ErrorMessage"]` when `CMS.Api` returns a non-success HTTP status.

## Side Effects
- Executes HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/fees/*` and `api/v1/master-data/*`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams PDF, Excel, and XML file downloads.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
