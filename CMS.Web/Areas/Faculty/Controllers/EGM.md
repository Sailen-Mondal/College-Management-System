# CMS.Web/Areas/Faculty/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 05 (Faculty and Staff Management). Coordinates faculty profiles, subject allocations, leave balances and approval workflows, workload summaries, monthly payroll Excel exports, and anonymous student feedback via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Faculty workspace requests.
- `HomeController.cs:HomeController.Index(string tab = "profiles", long? departmentId = null, long? academicYearId = null, long? facultyId = null, int? year = null, int? month = null)` - `[HttpGet]` loads master-data lookups, faculty directory, profiles, allocations, leave balances/requests, workload, payroll summary, and feedback summaries/comments.
- `HomeController.cs:HomeController.SaveProfile(UpsertFacultyProfileRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` saves faculty profile (`POST api/v1/faculty/profiles`).
- `HomeController.cs:HomeController.SaveAllocation(UpsertSubjectAllocationRequest request)` and `ToggleAllocation(long subjectAllocationId, bool isActive)` - `[HttpPost, ValidateAntiForgeryToken]` create/toggle subject allocations.
- `HomeController.cs:HomeController.SaveLeaveBalance(UpsertLeaveBalanceRequest request)`, `ApplyLeave(ApplyFacultyLeaveRequest request)`, `ReviewLeave(long leaveRequestId, ReviewFacultyLeaveRequest request)`, and `CancelLeave(long leaveRequestId, string reviewerRemarks)` - `[HttpPost, ValidateAntiForgeryToken]` execute faculty leave workflows.
- `HomeController.cs:HomeController.ExportPayroll(int year, int month, long? departmentId = null)` - `[HttpGet]` streams `cms-faculty-payroll-{year:0000}-{month:00}.xlsx` from `GET api/v1/faculty/payroll/export`.
- `HomeController.cs:HomeController.SubmitFeedback(SubmitFacultyFeedbackRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` submits faculty feedback (`POST api/v1/faculty/feedback`).

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on all 8 POST actions.
- `Index` clamps `year` to `[2000, 2100]` and `month` to `[1, 12]` (falling back to `DateTime.UtcNow`), normalizes `tab` (default `"profiles"`), and fetches `FeedbackComments` only when `facultyId > 0`.
- Master data, faculty directory, and leave types are required reads (`GetApiAsync`); secondary tabs use best-effort `TryGetApiAsync` reads so role-scoped restrictions do not crash the page.

## Side Effects
- Performs HTTP GET, POST, and PATCH calls via `CmsApiClientFactory.Instance` to `api/v1/faculty/*` and `api/v1/master-data/*`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.
- Streams `.xlsx` binary downloads on `ExportPayroll`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
