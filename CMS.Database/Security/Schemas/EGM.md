# CMS.Database/Security/Schemas

## Overview
Defines the 14 domain-isolated SQL Server schemas that partition tables, types, sequences, and stored procedures across the College Management System modules.

## Interface
- `[adm.sql:adm]`: Admissions, merit lists, and enrolment conversion.
- `[att.sql:att]`: Period-wise attendance, alert cooldowns, and biometric imports.
- `[audit.sql:audit]`: Immutable entity audit trails and DPDP Act 2023 tracking.
- `[auth.sql:auth]`: Authentication, RBAC, sessions, and navigation menus.
- `[comm.sql:comm]`: Notices, templates, outbox jobs, events, and helpdesk.
- `[exam.sql:exam]`: Exam schedules, hall tickets, marks, and CBCS results.
- `[fac.sql:fac]`: Faculty profiles, subject allocations, leaves, and feedback.
- `[fee.sql:fee]`: Fee structures, demands, payments, receipts, and concessions.
- `[ht.sql:ht]`: Hostel rooms/allocations and transport routes/vehicles.
- `[lib.sql:lib]`: Library catalog, circulation, reservations, and fines.
- `[logging.sql:logging]`: Isolated structured application logging.
- `[mst.sql:mst]`: Master data, academic years, programs, courses, and regulations.
- `[sis.sql:sis]`: Student Information System, certificates, and parent-ward maps.
- `[tt.sql:tt]`: Period slots, rooms, weekly timetables, and substitutes.

## Invariants
- All 14 schemas are created with `AUTHORIZATION [dbo]`.

## Side Effects
- Static DDL definitions creating 14 database schemas; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
