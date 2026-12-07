# CMS.Models.HostelTransport

## Overview
Defines dependency-free DTOs and static constants for Module 11 Hostel and Transport (`FR-HST-01..02`, `FR-TRN-01..02`), covering hostels, rooms, bed allocations, monthly hostel/mess fee billing, transport routes, stops, vehicles, and student transport pass allocations.

## Interface
- `[HostelTransportDtos.cs:HostelTransportConstants]`: Static string arrays `HostelTypes` (`Boys`, `Girls`, `CoEd`), `RoomTypes` (`Single`, `Double`, `Triple`, `Dorm`), and `VehicleTypes` (`Bus`, `Van`).
- `[HostelTransportDtos.cs:HostelDto]` and `[HostelTransportDtos.cs:UpsertHostelRequest]`: Hostel master contracts (defaults: `HostelType = "Boys"`, `MonthlyHostelFeeInr = 4500.00m`, `MonthlyMessFeeInr = 3200.00m`).
- `[HostelTransportDtos.cs:HostelRoomDto]` and `[HostelTransportDtos.cs:UpsertHostelRoomRequest]`: Room inventory and bed occupancy contracts (defaults: `BlockName = "Block A"`, `RoomType = "Double"`, `BedCapacity = 2`).
- `[HostelTransportDtos.cs:HostelAllocationDto]`, `[HostelTransportDtos.cs:AllocateHostelBedRequest]`, and `[HostelTransportDtos.cs:HostelAllocationResultDto]`: Student bed allocation and mess opt-in contracts.
- `[HostelTransportDtos.cs:HostelFeeChargeDto]` and `[HostelTransportDtos.cs:GenerateHostelChargesRequest]`: Monthly hostel/mess charge generation and fee demand sync status contracts.
- `[HostelTransportDtos.cs:TransportRouteDto]` and `[HostelTransportDtos.cs:UpsertTransportRouteRequest]`: Transport route contracts (`EndPoint = "Campus Main Gate"`, `DefaultTermFeeInr = 12000.00m`).
- `[HostelTransportDtos.cs:TransportStopDto]` and `[HostelTransportDtos.cs:UpsertTransportStopRequest]`: Ordered route stop contracts (`PickupTimeLabel = "08:00 AM"`, `TermFeeInr = 10000.00m`).
- `[HostelTransportDtos.cs:TransportVehicleDto]` and `[HostelTransportDtos.cs:UpsertTransportVehicleRequest]`: Fleet vehicle and driver metadata (`VehicleType = "Bus"`, `SeatCapacity = 42`).
- `[HostelTransportDtos.cs:TransportAllocationDto]`, `[HostelTransportDtos.cs:AssignTransportPassRequest]`, and `[HostelTransportDtos.cs:TransportAllocationResultDto]`: Student transport pass assignment and fee sync contracts.

## Invariants
- None (pure dependency-free POCOs and static constant arrays; no data annotations or runtime validation logic).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
