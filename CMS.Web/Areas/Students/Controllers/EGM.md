# CMS.Web/Areas/Students/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 04 (Student Information System). Handles student directory search, Student 360 profile inspection, student upserts, bulk semester promotions, certificate PDF issuance, and Excel directory export via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Students SIS operations.
- `HomeController.cs:HomeController.Index(string tab = "directory", string searchTerm = "", long? studentId = null)` - `[HttpGet]` loads academic years, active programs, filtered student directory, certificates, and `Student360Dto` for the selected student.
- `HomeController.cs:HomeController.SaveStudent(UpsertStudentRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` upserts student profiles via `POST api/v1/students`.
- `HomeController.cs:HomeController.BulkPromote(BulkPromoteStudentsRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` executes bulk student promotion via `POST api/v1/students/promote`.
- `HomeController.cs:HomeController.IssueCertificate(IssueCertificateRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` issues a PDF certificate at `POST api/v1/students/certificates/issue` and streams `cms-{CertificateType}-{StudentId}.pdf`.
- `HomeController.cs:HomeController.ExportStudentsExcel(string searchTerm = "")` - `[HttpGet]` streams `cms-students-directory.xlsx` from `GET api/v1/students/export`.

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on all POST mutations.
- `searchTerm` is trimmed and URL-encoded via `HttpUtility.UrlEncode`; `SelectedStudentId` defaults to `Students[0].StudentId` when `studentId` is null and `Students` is non-empty.
- `PostActionAsync` requires both HTTP 2xx and `ApiEnvelope.Success == true`; `IssueCertificate` and `ExportStudentsExcel` redirect with `TempData["ErrorMessage"]` on non-success HTTP status.

## Side Effects
- Executes HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/students/*` and `api/v1/master-data/*`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams `.pdf` and `.xlsx` binary file downloads.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
