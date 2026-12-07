# CMS.Database/ht/StoredProcedures

## Overview
Implements 18 stored procedures in the `ht` schema for hostel, room, route, stop, and vehicle CRUD/listing, atomic capacity-checked bed and bus pass allocation and vacation, and idempotent monthly hostel fee charge generation.

## Interface
- `[usp_HT_Hostel_List.sql:ht.usp_HT_Hostel_List]`, `[usp_HT_Hostel_Upsert.sql:ht.usp_HT_Hostel_Upsert]`, `[usp_HT_HostelRoom_List.sql:ht.usp_HT_HostelRoom_List]`, `[usp_HT_HostelRoom_Upsert.sql:ht.usp_HT_HostelRoom_Upsert]`: Hostel and room listing with live bed availability and natural-key upserts.
- `[usp_HT_HostelAllocation_List.sql:ht.usp_HT_HostelAllocation_List]`, `[usp_HT_HostelAllocation_Allocate.sql:ht.usp_HT_HostelAllocation_Allocate]`, `[usp_HT_HostelAllocation_Vacate.sql:ht.usp_HT_HostelAllocation_Vacate]`: Hostel allocation listing, atomic bed allocation, and vacate processing.
- `[usp_HT_HostelCharge_Generate.sql:ht.usp_HT_HostelCharge_Generate]`, `[usp_HT_HostelCharge_List.sql:ht.usp_HT_HostelCharge_List]`: Idempotent monthly hostel/mess charge generation and charge listing.
- `[usp_HT_TransportRoute_List.sql:ht.usp_HT_TransportRoute_List]`, `[usp_HT_TransportRoute_Upsert.sql:ht.usp_HT_TransportRoute_Upsert]`, `[usp_HT_TransportStop_List.sql:ht.usp_HT_TransportStop_List]`, `[usp_HT_TransportStop_Upsert.sql:ht.usp_HT_TransportStop_Upsert]`, `[usp_HT_TransportVehicle_List.sql:ht.usp_HT_TransportVehicle_List]`, `[usp_HT_TransportVehicle_Upsert.sql:ht.usp_HT_TransportVehicle_Upsert]`: Route, stop, and vehicle listing and upserts.
- `[usp_HT_TransportAllocation_List.sql:ht.usp_HT_TransportAllocation_List]`, `[usp_HT_TransportAllocation_Assign.sql:ht.usp_HT_TransportAllocation_Assign]`, `[usp_HT_TransportAllocation_Vacate.sql:ht.usp_HT_TransportAllocation_Vacate]`: Bus pass listing, atomic seat-checked pass assignment, and vacate processing.

## Invariants
- All 18 procedures enforce `SET NOCOUNT ON`; all 11 mutating procedures enforce `SET XACT_ABORT ON`.
- `usp_HT_HostelAllocation_Allocate` and `usp_HT_TransportAllocation_Assign` execute in `BEGIN TRAN` with `UPDLOCK, HOLDLOCK`, returning `ResultCode` (`0` success, `-1` invalid/inactive resource or route/stop mismatch, `-2` full capacity, `-3` duplicate active allocation for `(StudentId, AcademicYearId)`).
- `usp_HT_HostelAllocation_Vacate` and `usp_HT_TransportAllocation_Vacate` guard `AllocationStatus = 'Active'` under `UPDLOCK, HOLDLOCK` and floor decremented occupancy at `0`.
- `usp_HT_HostelCharge_Generate` skips already-billed `(AllocationId, BillingMonth)` rows and sets `MessFeeInr = 0.00` when `IsMessOpted = 0`.

## Side Effects
- Mutates `ht.Hostels`, `ht.HostelRooms` (`OccupiedBeds`), `ht.HostelAllocations`, `ht.HostelFeeCharges`, `ht.TransportRoutes`, `ht.TransportStops`, `ht.TransportVehicles` (`OccupiedSeats`), and `ht.TransportAllocations` in write procedures.
- Read-only SELECT only: `usp_HT_Hostel_List`, `usp_HT_HostelRoom_List`, `usp_HT_HostelAllocation_List`, `usp_HT_HostelCharge_List`, `usp_HT_TransportRoute_List`, `usp_HT_TransportStop_List`, `usp_HT_TransportVehicle_List`, `usp_HT_TransportAllocation_List`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
