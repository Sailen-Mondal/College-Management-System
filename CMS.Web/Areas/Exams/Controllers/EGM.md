# CMS.Web/Areas/Exams/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 08 (Examinations and Results). Handles exam cycle inspection, hall ticket eligibility evaluation, result processing and publishing, and PDF downloads for hall tickets and grade cards via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Examinations.
- `HomeController.cs:HomeController.Index(string tab = "datesheet", long? cycleId = null)` - `[HttpGet]` loads exam cycles, types, datesheets, hall tickets, marks, results, cycle analytics, and student directory lists.
- `HomeController.cs:HomeController.EvaluateHallTicket(EvaluateHallTicketRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` posts hall ticket eligibility evaluation to `POST api/v1/exams/hall-tickets/evaluate`.
- `HomeController.cs:HomeController.ProcessResults(long examCycleId)` - `[HttpPost, ValidateAntiForgeryToken]` triggers result computation at `POST api/v1/exams/cycles/{examCycleId}/process-results`.
- `HomeController.cs:HomeController.PublishResults(long examCycleId)` - `[HttpPost, ValidateAntiForgeryToken]` publishes exam results at `POST api/v1/exams/cycles/{examCycleId}/publish-results`.
- `HomeController.cs:HomeController.DownloadHallTicketPdf(long examCycleId, long studentId)` - `[HttpGet]` streams `cms-hall-ticket-{studentId}.pdf` from `GET api/v1/exams/hall-tickets/{examCycleId}/{studentId}/pdf`.
- `HomeController.cs:HomeController.DownloadGradeCardPdf(long examCycleId, long studentId)` - `[HttpGet]` streams `cms-gradecard-{studentId}.pdf` from `GET api/v1/exams/results/{examCycleId}/{studentId}/pdf`.

## Invariants
- Requires `[Authorize]` across all actions and `[ValidateAntiForgeryToken]` on all POST mutations.
- `Index` normalizes `tab` (default `"datesheet"`), defaults `SelectedCycleId` to the first exam cycle if `cycleId` is null, and scopes cycle-dependent queries (`examCycleId`, analytics) to `cid > 0`.
- PDF download actions redirect to `Index` with `TempData["ErrorMessage"]` when `CMS.Api` returns a non-success HTTP status.

## Side Effects
- Executes HTTP GET and POST calls via `CmsApiClientFactory.Instance` to `api/v1/exams/*` and `api/v1/students`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams `application/pdf` file responses for hall tickets and grade cards.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
