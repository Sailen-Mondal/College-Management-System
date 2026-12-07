# CMS.DataAccess/HostelTransport

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 11 Hostel and Transport (`ht` schema), covering hostels, rooms, bed allocations/vacations, monthly hostel charges, transport routes, stops, vehicles, and student transport passes.

## Interface
- `[IHostelTransportRepository.cs:IHostelTransportRepository]` - Repository contract exposing `ListHostelsAsync`, `UpsertHostelAsync`, `ListHostelRoomsAsync`, `UpsertHostelRoomAsync`, `ListHostelAllocationsAsync`, `AllocateHostelBedAsync`, `VacateHostelBedAsync`, `ListHostelChargesAsync`, `GenerateHostelChargesAsync`, `ListTransportRoutesAsync`, `UpsertTransportRouteAsync`, `ListTransportStopsAsync`, `UpsertTransportStopAsync`, `ListTransportVehiclesAsync`, `UpsertTransportVehicleAsync`, `ListTransportAllocationsAsync`, `AssignTransportPassAsync`, and `VacateTransportPassAsync`.
- `[SqlHostelTransportRepository.cs:SqlHostelTransportRepository]` - Sealed implementation executing `[ht].[usp_HT_Hostel_List]`, `[ht].[usp_HT_Hostel_Upsert]`, `[ht].[usp_HT_HostelRoom_List]`, `[ht].[usp_HT_HostelRoom_Upsert]`, `[ht].[usp_HT_HostelAllocation_List]`, `[ht].[usp_HT_HostelAllocation_Allocate]`, `[ht].[usp_HT_HostelAllocation_Vacate]`, `[ht].[usp_HT_HostelCharge_List]`, `[ht].[usp_HT_HostelCharge_Generate]`, `[ht].[usp_HT_TransportRoute_List]`, `[ht].[usp_HT_TransportRoute_Upsert]`, `[ht].[usp_HT_TransportStop_List]`, `[ht].[usp_HT_TransportStop_Upsert]`, `[ht].[usp_HT_TransportVehicle_List]`, `[ht].[usp_HT_TransportVehicle_Upsert]`, `[ht].[usp_HT_TransportAllocation_List]`, `[ht].[usp_HT_TransportAllocation_Assign]`, and `[ht].[usp_HT_TransportAllocation_Vacate]` via `ISqlHelper`.

## Invariants
- `SqlHostelTransportRepository` requires a non-null `ISqlHelper` instance at construction.
- Write operations reject null request objects via `ArgumentNullException.ThrowIfNull`.
- Allocation stored procedures (`AllocateHostelBedAsync`, `AssignTransportPassAsync`) return `ResultCode = -1` if no row is returned.
- Date parameters (`AllocatedFromDate`, `VacatedDate`) are truncated via `.Date` and bound as `SqlDbType.Date`.

## Side Effects
- Reads and mutates hostel configurations, room capacity occupancy, bed allocations, generated monthly fee charges, and transport routes/stops/vehicles/passes in the `[ht]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
