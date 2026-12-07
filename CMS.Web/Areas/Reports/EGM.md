# CMS.Web/Areas/Reports

## Overview
ASP.NET MVC 5 Area package for Module 14 (Reports, Audit Logs, NAAC MIS, and DPDP Compliance). Registers the `Reports` route namespace (`Reports/{controller}/{action}/{id}`) and groups the Audit Log Viewer controller, MIS/DPDP controller, and their ViewModels.

## Interface
- `ReportsAreaRegistration.cs:ReportsAreaRegistration` - `AreaRegistration` subclass with `AreaName => "Reports"`, mapping `"Reports_default"` to `CMS.Web.Areas.Reports.Controllers` (`Home/Index` default).
- `./Controllers/EGM.md` - Role-restricted `HomeController` (Audit Log Viewer) and `MisController` (KPIs, NAAC Excel/PDF exports, DPDP consent/erasure).
- `./Models/EGM.md` - `AuditLogViewerViewModel` and `MisAndDpdpViewModel`.

## Invariants
- Route `"Reports_default"` restricts controller resolution strictly to `CMS.Web.Areas.Reports.Controllers`.
- Audit log viewing is restricted to `SUPER_ADMIN`, `PRINCIPAL`, and `REGISTRAR`; MIS/DPDP endpoints require `[Authorize]` and `[ValidateAntiForgeryToken]` on mutations.

## Side Effects
- `ReportsAreaRegistration.RegisterArea` registers `"Reports_default"` in `AreaRegistrationContext`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
