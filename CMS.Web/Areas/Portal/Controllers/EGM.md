# CMS.Web/Areas/Portal/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 13 (Student and Parent Self-Service Portal). Loads the personalized student/parent dashboard, submits profile correction requests, and downloads self-service Bonafide certificates via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Portal operations.
- `HomeController.cs:HomeController.Index(long? studentId = null)` - `[HttpGet]` fetches `GET api/v1/portal/dashboard` (optionally scoped by `?studentId=...`).
- `HomeController.cs:HomeController.SubmitProfileUpdate(SubmitProfileUpdateRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` posts correction requests to `POST api/v1/portal/profile-requests`.
- `HomeController.cs:HomeController.DownloadBonafide(long studentId)` - `[HttpPost, ValidateAntiForgeryToken]` requests a Bonafide PDF from `POST api/v1/students/certificates/issue` and returns `cms-bonafide-{studentId}.pdf`.

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on both POST actions.
- `Index` resolves `SelectedStudentId` from `Dashboard.Student.StudentId` when available and preserves existing `TempData["ErrorMessage"]` on API load exceptions.
- `DownloadBonafide` redirects to `Index` with `TempData["ErrorMessage"]` when `CMS.Api` returns a non-success HTTP status.

## Side Effects
- Executes HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/portal/*` and `api/v1/students/certificates/issue`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams `application/pdf` file responses on `DownloadBonafide`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
