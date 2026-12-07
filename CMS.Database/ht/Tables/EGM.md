# CMS.Database/ht/Tables

## Overview
Defines the 8 relational tables for Hostel and Transport (`ht`) management, covering hostel buildings, rooms/beds, student hostel allocations, monthly hostel/mess fee charges, transport routes, stops, vehicles, and student bus pass allocations.

## Interface
- `[Hostels.sql:ht.Hostels]`: Campus hostel buildings and monthly hostel/mess fee tariffs (`HostelId` PK, `HostelCode` UQ, `HostelType`, `MonthlyHostelFeeInr`, `MonthlyMessFeeInr`, `IsActive`).
- `[HostelRooms.sql:ht.HostelRooms]`: Hostel rooms and live bed occupancy (`RoomId` PK, `HostelId`, `BlockName`, `RoomNumber`, `RoomType`, `BedCapacity`, `OccupiedBeds`, `IsActive`).
- `[HostelAllocations.sql:ht.HostelAllocations]`: Student room allocations and vacate history (`AllocationId` PK, `RoomId`, `HostelId`, `AcademicYearId`, `StudentId`, `BedLabel`, `AllocatedFromDate`, `VacatedDate`, `AllocationStatus`, `IsMessOpted`; index `IX_ht_HostelAllocations_Student`).
- `[HostelFeeCharges.sql:ht.HostelFeeCharges]`: Monthly hostel/mess charges with Fees module sync status (`ChargeId` PK, `AllocationId`, `StudentId`, `AcademicYearId`, `BillingMonth`, `HostelFeeInr`, `MessFeeInr`, `TotalAmountInr`, `FeeDemandId`, `FeeSyncStatus`).
- `[TransportRoutes.sql:ht.TransportRoutes]`: College bus routes (`RouteId` PK, `RouteCode` UQ, `RouteName`, `StartPoint`, `EndPoint`, `DefaultTermFeeInr`, `IsActive`).
- `[TransportStops.sql:ht.TransportStops]`: Route boarding stops and stop-wise term fees (`StopId` PK, `RouteId`, `StopName`, `StopOrder`, `PickupTimeLabel`, `TermFeeInr`).
- `[TransportVehicles.sql:ht.TransportVehicles]`: Fleet vehicles and live seat occupancy (`VehicleId` PK, `RegistrationNo` UQ, `RouteId`, `VehicleType`, `SeatCapacity`, `OccupiedSeats`, `DriverName`, `DriverPhone`, `IsActive`).
- `[TransportAllocations.sql:ht.TransportAllocations]`: Student bus pass allocations and fee sync state (`TransportAllocationId` PK, `RouteId`, `StopId`, `VehicleId`, `AcademicYearId`, `StudentId`, `PassNumber` UQ, `TermFeeInr`, `FeeDemandId`, `FeeSyncStatus`, `AllocationStatus`; index `IX_ht_TransportAllocations_Student`).

## Invariants
- Enforces unique constraints `UQ_ht_Hostels_Code`, `UQ_ht_HostelRooms_Room`, `UQ_ht_HostelCharges_AllocMonth`, `UQ_ht_TransportRoutes_Code`, `UQ_ht_TransportStops_Name`, `UQ_ht_TransportVehicles_Reg`, and `UQ_ht_TransportAllocations_Pass`.
- Enforces capacity bounds `0 <= OccupiedBeds <= BedCapacity` (`BedCapacity > 0`) on `ht.HostelRooms` and `0 <= OccupiedSeats <= SeatCapacity` (`SeatCapacity > 0`) on `ht.TransportVehicles`.
- Enforces domain CHECK constraints for `HostelType`, `RoomType`, `AllocationStatus` (`Active`, `Vacated`), and `FeeSyncStatus` (`Pending`, `Synced`, `Waived`), plus FKs to `mst.AcademicYears` and intra-schema parents.

## Side Effects
- Static DDL definitions creating 8 `[ht]` schema tables, constraints, defaults, and 2 nonclustered indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
