# CMS.Web/Areas/HostelTransport/Controllers

## Overview
Thin ASP.NET MVC 5 BFF controller layer for Module 11 (Hostel and Transport). Manages hostel room/bed allocations, vacating beds, generating monthly hostel charges, and assigning/vacating student transport passes via `CMS.Api`.

## Interface
- `HomeController.cs:HomeController` - `[Authorize]` MVC `Controller` for Hostel and Transport operations.
- `HomeController.cs:HomeController.Index(string tab = "hostels", long? academicYearId = null)` - `[HttpGet]` loads academic years, hostels, hostel rooms, hostel allocations, hostel charges, transport routes, stops, vehicles, and transport allocations.
- `HomeController.cs:HomeController.AllocateHostelBed(AllocateHostelBedRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` allocates a bed via `POST api/v1/hostel-transport/hostel-allocations`.
- `HomeController.cs:HomeController.VacateHostelBed(long allocationId, long? academicYearId)` - `[HttpPost, ValidateAntiForgeryToken]` vacates a bed via `POST api/v1/hostel-transport/hostel-allocations/{allocationId}/vacate`.
- `HomeController.cs:HomeController.GenerateHostelCharges(GenerateHostelChargesRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` generates monthly hostel charges via `POST api/v1/hostel-transport/hostel-charges/generate`.
- `HomeController.cs:HomeController.AssignTransport(AssignTransportPassRequest request)` - `[HttpPost, ValidateAntiForgeryToken]` assigns a transport pass via `POST api/v1/hostel-transport/transport-allocations`.
- `HomeController.cs:HomeController.VacateTransport(long transportAllocationId, long? academicYearId)` - `[HttpPost, ValidateAntiForgeryToken]` vacates a transport pass via `POST api/v1/hostel-transport/transport-allocations/{transportAllocationId}/vacate`.

## Invariants
- Requires `[Authorize]` across the controller and `[ValidateAntiForgeryToken]` on all POST mutations.
- `Index` normalizes `tab` (default `"hostels"`) and defaults `SelectedAcademicYearId` to the current default academic year or the first available year.
- Master-data/infrastructure lookups (`academic-years`, `hostels`, `hostel-rooms`, `routes`, `stops`, `vehicles`) are required (`GetApiAsync`); allocations and charges are best-effort (`TryGetApiAsync`).

## Side Effects
- Executes HTTP GET and POST requests via `CmsApiClientFactory.Instance` to `api/v1/hostel-transport/*` and `api/v1/master-data/academic-years`.
- Reads and writes `TempData["StatusMessage"]` and `TempData["ErrorMessage"]`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
