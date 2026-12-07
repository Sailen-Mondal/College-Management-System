# CMS.Web/Areas/Timetable/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 06 (Timetable and Substitutions). Coordinates section/faculty/room timetable grids, A4 print views, PDF exports, period slot and room setup, timetable entry creation/toggling, and substitute teacher workflows via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Timetable operations.
- `HomeController.cs:HomeController.Index(string tab = "grid", string viewType = "section", long? academicYearId = null, int? semesterNumber = null, long? sectionId = null, long? facultyId = null, long? roomId = null, string labBatch = null)` - `[HttpGet]` loads master/faculty lookups, period slots, rooms, scoped timetable entries, optional lab-batch filtering, full year entries, and substitute assignments.
- `HomeController.cs:HomeController.Print(string viewType = "section", long? targetId = null, long? academicYearId = null, int? semesterNumber = null)` - `[HttpGet]` renders the print-optimized timetable view.
- `HomeController.cs:HomeController.ExportPdf(string viewType = "section", long? targetId = null, long? academicYearId = null, int? semesterNumber = null)` - `[HttpGet]` streams `cms-timetable-{viewType}-{targetId}.pdf` from `GET api/v1/timetable/export/pdf`.
- `HomeController.cs:HomeController.SavePeriodSlot(UpsertPeriodSlotRequest request)`, `SaveRoom(UpsertRoomRequest request)`, `SaveEntry(UpsertTimetableEntryRequest request)`, `ToggleEntryStatus(long timetableEntryId, bool isActive)`, `AssignSubstitute(AssignSubstituteRequest request)`, and `UpdateSubstituteStatus(long substituteAssignmentId, UpdateSubstituteStatusRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` persist timetable and substitution changes.

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on all 6 POST actions.
- `NormalizeViewType` constrains `viewType` to `"faculty"`, `"room"`, or default `"section"`; `SelectedLabBatch` is uppercased and filters entries to `"ALL"` or matching `LabBatchCode`.
- `ExportPdf` rejects `effectiveTarget <= 0` before calling `CMS.Api`, redirecting with `TempData["ErrorMessage"]`.
- `ExecuteJsonAsync` requires HTTP 2xx and `ApiEnvelope.Success == true`, falling back to `ProblemDetailsDto` detail/title extraction on failure.

## Side Effects
- Executes HTTP GET, POST, and PATCH requests via `CmsApiClientFactory.Instance` to `api/v1/timetable/*`, `api/v1/master-data/*`, and `api/v1/faculty/*`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams `application/pdf` file downloads on `ExportPdf`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
