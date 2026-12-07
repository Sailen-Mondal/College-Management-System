# CMS.Database/ht

## Overview
Groups the database tables and stored procedures for the Hostel and Transport (`ht`) schema, managing hostel buildings, rooms, bed allocations, monthly hostel/mess fee billing, transport routes, stops, fleet vehicles, and student bus pass allocations.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 18 stored procedures for hostel/room/route/stop/vehicle CRUD, capacity-checked bed and bus pass allocation/vacation, and monthly charge generation.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 8 tables (`Hostels`, `HostelRooms`, `HostelAllocations`, `HostelFeeCharges`, `TransportRoutes`, `TransportStops`, `TransportVehicles`, `TransportAllocations`).
