# CMS.Database

## Overview
Classic SSDT SQL Server database project (`Sql150` / Azure SQL compatible) organized into 14 domain schemas, yearly audit partitioning storage, least-privilege security roles (`cms_app` EXECUTE-only, `cms_log_writer` isolated logging), and idempotent post-deployment seed scripts. All data access from `CMS.DataAccess` executes exclusively through stored procedures (`usp_<Module>_<Entity>_<Action>`).

## Subdirectories & Boundaries
- `adm`: [./adm/EGM.md](./adm/EGM.md) - Admissions schema (`adm`) tables and stored procedures for cycles, online applications, documents, merit lists, and stage logs.
- `att`: [./att/EGM.md](./att/EGM.md) - Attendance schema (`att`) TVPs, tables, and stored procedures for period sessions, markings, rosters, 168-hour alert cooldowns, condonation, and biometric punches.
- `audit`: [./audit/EGM.md](./audit/EGM.md) - Audit & DPDP schema (`audit`) tables and stored procedures for yearly partitioned audit trails, DPDP consent/erasure, and KPI/NAAC reporting.
- `auth`: [./auth/EGM.md](./auth/EGM.md) - Authentication & RBAC schema (`auth`) tables and stored procedures for users, roles, permissions, menus, refresh-token rotation, 2FA, and password resets.
- `comm`: [./comm/EGM.md](./comm/EGM.md) - Communication & Outbox schema (`comm`) tables and stored procedures for notices, events, helpdesk, in-app notifications, templates, outbox jobs, and SMS sandbox.
- `exam`: [./exam/EGM.md](./exam/EGM.md) - Examination schema (`exam`) tables and stored procedures for exam types, cycles, clash-checked date sheets, hall tickets, marks, moderations, and CBCS results.
- `fac`: [./fac/EGM.md](./fac/EGM.md) - Faculty schema (`fac`) tables and stored procedures for faculty profiles, subject allocations, workload, leaves, payroll summaries, and anonymous feedback.
- `fee`: [./fee/EGM.md](./fee/EGM.md) - Fees & Finance schema (`fee`) sequence, tables, and stored procedures for fee structures, demands, payments, cheque clearance, concessions, refunds, and webhooks.
- `ht`: [./ht/EGM.md](./ht/EGM.md) - Hostel & Transport schema (`ht`) tables and stored procedures for hostels, rooms, bed allocations, monthly charges, routes, stops, vehicles, and bus passes.
- `lib`: [./lib/EGM.md](./lib/EGM.md) - Library schema (`lib`) tables and stored procedures for catalog books, copies, members, borrowing policies, circulation loans, fines, and reservations.
- `logging`: [./logging/EGM.md](./logging/EGM.md) - Isolated structured logging schema (`logging`) TVP, `AppLogs` table, and bulk-insert stored procedure.
- `mst`: [./mst/EGM.md](./mst/EGM.md) - Master Data schema (`mst`) tables and stored procedures for institution profile, academic years, semesters, holidays, departments, programs, regulations, grading, courses, sections, and fee heads.
- `Scripts`: [./Scripts/EGM.md](./Scripts/EGM.md) - Post-deployment SQLCMD orchestration and 14 idempotent module seed scripts.
- `Security`: [./Security/EGM.md](./Security/EGM.md) - Least-privilege database roles (`cms_app`, `cms_log_writer`) and 14 domain schema definitions.
- `sis`: [./sis/EGM.md](./sis/EGM.md) - Student Information System & Portal schema (`sis`) tables and stored procedures for students, promotions, certificates, parent-ward links, and profile update requests.
- `Storage`: [./Storage/EGM.md](./Storage/EGM.md) - Yearly `RANGE RIGHT` partition function and scheme (`PF_AuditLog_Yearly`, `PS_AuditLog_Yearly`) for 7-year audit retention.
- `tt`: [./tt/EGM.md](./tt/EGM.md) - Timetable schema (`tt`) tables and stored procedures for period slots, rooms, 4-way clash-checked weekly schedules, and substitute assignments.
