# HostelTransport (`CMS.Business/HostelTransport`)

## Overview
Implements Module 11 (Hostel and Transport, `FR-HST-01..02`, `FR-TRN-01..02`) business services for managing hostels, rooms, bed allocations and vacating, monthly hostel fee charge generation, and transport routes, stops, vehicles, and bus pass assignments/vacating with cross-module fee demand creation.

## Interface
- `[IHostelTransportService.cs:IHostelTransportService]`: Public service contract (`ListHostelsAsync`, `UpsertHostelAsync`, `ListHostelRoomsAsync`, `UpsertHostelRoomAsync`, `ListHostelAllocationsAsync`, `AllocateHostelBedAsync`, `VacateHostelBedAsync`, `ListHostelChargesAsync`, `GenerateHostelChargesAsync`, `ListTransportRoutesAsync`, `UpsertTransportRouteAsync`, `ListTransportStopsAsync`, `UpsertTransportStopAsync`, `ListTransportVehiclesAsync`, `UpsertTransportVehicleAsync`, `ListTransportAllocationsAsync`, `AssignTransportPassAsync`, `VacateTransportPassAsync`).
- `[HostelTransportService.cs:HostelTransportService]`: Sealed implementation of `IHostelTransportService` taking `IHostelTransportRepository` and optional `ICurrentUserContext`, `IAuditService`, and `IFeeDemandIssuer`.
- Subdirectories: None.

## Invariants
- `[HostelTransportService.cs:HostelTransportService]`: Throws `ArgumentNullException` if `repository` is null; mutating methods throw `ArgumentNullException` if `request` is null.
- `[HostelTransportService.cs:EnsureWardenOrAdmin]`: When authenticated, write/allocation/vacate/charge-generation operations require `WARDEN`, `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` (`UnauthorizedAccessException`).
- `[HostelTransportService.cs:EnforceStudentOrWardReadScope]`: Restricts `STUDENT` callers to their own `StudentId` and `PARENT` callers to `WardStudentIds` on `ListHostelAllocationsAsync`, `ListHostelChargesAsync`, and `ListTransportAllocationsAsync`.
- `[HostelTransportService.cs:ThrowIfDomainError]`: Maps repository domain `ResultCode` on `AllocateHostelBedAsync` and `AssignTransportPassAsync` (`-1` -> `KeyNotFoundException`, other non-zero -> `InvalidOperationException`); `VacateHostelBedAsync` and `VacateTransportPassAsync` throw `KeyNotFoundException` when zero rows are updated.

## Side Effects
- Database reads/writes through `IHostelTransportRepository`.
- Cross-module fee demand creation via optional `IFeeDemandIssuer.CreateDemandFromServiceAsync` in `GenerateHostelChargesAsync` (`HOSTEL-MESS`, 10-day due date) and `AssignTransportPassAsync` (`TRANSPORT`, 15-day due date).
- Audit trail writes via optional `IAuditService.WriteAsync` across hostel, room, bed allocation/vacate, monthly charge generation, route, stop, vehicle, and transport pass mutations.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
