# CMS.Database/tt

## Overview
Groups the database tables and stored procedures for the Timetable Management (`tt`) schema, covering period slots, campus rooms, 4-way clash-checked weekly class schedules, and leave-backed faculty substitute assignments.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 14 stored procedures for period slot/room CRUD, section lookup, 4-way clash-checked timetable scheduling, and substitute assignment/status lifecycle.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 4 tables (`PeriodSlots`, `Rooms`, `TimetableEntries`, `TimetableSubstitutes`).
