# CMS.Web/Areas/MasterData/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 02 (Master Data and Configuration). Manages academic years (including lifecycle state transitions), departments, programs, courses, sections, regulations, fee heads, holidays, institution profile, and Excel bulk import/export templates via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Master Data administration.
- `HomeController.cs:HomeController.Index(string tab = "years")` - `[HttpGet]` loads institution profile, academic years, departments, programs, courses, sections, regulations, fee heads, and holidays.
- `HomeController.cs:HomeController.SaveAcademicYear(UpsertAcademicYearRequest request)` and `TransitionAcademicYearState(long academicYearId, UpdateAcademicYearStateRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` create/update academic years and patch lifecycle states.
- `HomeController.cs:HomeController.SaveDepartment(...)`, `SaveProgram(...)`, `SaveCourse(...)`, `SaveSection(...)`, `SaveRegulation(...)`, `SaveFeeHead(...)`, `SaveHoliday(...)`, `SaveInstitutionProfile(...)` - `[HttpPost, ValidateAntiForgeryToken]` upsert master entities (`POST` or `PUT` for institution).
- `HomeController.cs:HomeController.DownloadTemplate(string entityType)` and `ExportExcel(string entityType)` - `[HttpGet]` proxy `.xlsx` template and export streams from `CMS.Api`.
- `HomeController.cs:HomeController.BulkImport(string entityType, HttpPostedFileBase file)` - `[HttpPost, ValidateAntiForgeryToken]` forwards multipart `.xlsx` uploads to `POST api/v1/master-data/import/{entityType}`.

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on all POST mutations.
- `Index` normalizes `tab` (default `"years"`) and requires all 9 master-data `GetApiAsync` reads to succeed to mark `ApiConnected = true`.
- `BulkImport` rejects `null` or empty (`ContentLength <= 0`) files before calling `CMS.Api`; `entityType` is URL-encoded via `HttpUtility.UrlEncode`.
- `ExtractErrorMessage` resolves `ProblemDetailsDto.Detail`, then `Title`, then HTTP status code/reason phrase.

## Side Effects
- Executes HTTP GET, POST, PUT, and PATCH calls via `CmsApiClientFactory.Instance` to `api/v1/master-data/*`.
- Reads and writes `TempData["StatusMessage"]`, `TempData["ErrorMessage"]`, and `TempData["LastImportResult"]`.
- Streams `.xlsx` downloads in `DownloadTemplate` and `ExportExcel`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
