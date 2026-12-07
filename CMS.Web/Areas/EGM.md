# CMS.Web/Areas

## Overview
Groups all 14 ASP.NET MVC 5 functional Area modules under `CMS.Web`. Each Area acts as a thin, zero-database BFF slice that registers its own route prefix (`<Area>/{controller}/{action}/{id}`), binds DTOs from `CMS.Models`, and forwards authenticated or public user operations to `CMS.Api`.

## Subdirectories & Boundaries
- `Admissions`: [./Admissions/EGM.md](./Admissions/EGM.md) - Module 03 public application/tracking and staff scrutiny/merit-list Area (`api/v1/admissions`).
- `Attendance`: [./Attendance/EGM.md](./Attendance/EGM.md) - Module 07 roll-call capture, shortage alerts, condonation review, biometric CSV import, and register export Area (`api/v1/attendance`).
- `Auth`: [./Auth/EGM.md](./Auth/EGM.md) - Module 01 login, 2FA OTP, password lifecycle, OWIN + `InMemoryTokenVault` session sign-in, and admin user/RBAC hub (`api/v1/auth`).
- `Communication`: [./Communication/EGM.md](./Communication/EGM.md) - Module 12 notices, in-app notifications, calendar events, helpdesk tickets, outbox draining, and SMS sandbox Area (`api/v1/communication`).
- `Exams`: [./Exams/EGM.md](./Exams/EGM.md) - Module 08 exam cycles, datesheets, hall ticket evaluation/PDFs, result processing/publishing, and grade card PDFs (`api/v1/exams`).
- `Faculty`: [./Faculty/EGM.md](./Faculty/EGM.md) - Module 05 faculty profiles, subject allocations, leave workflows, workload, payroll export, and student feedback Area (`api/v1/faculty`).
- `Fees`: [./Fees/EGM.md](./Fees/EGM.md) - Module 09 fee demands, payments, cheque clearance, concessions, PDF receipts, outstanding Excel, and Tally XML export Area (`api/v1/fees`).
- `HostelTransport`: [./HostelTransport/EGM.md](./HostelTransport/EGM.md) - Module 11 hostel bed allocations, monthly hostel charges, and transport pass assignments Area (`api/v1/hostel-transport`).
- `Library`: [./Library/EGM.md](./Library/EGM.md) - Module 10 OPAC search, catalog/copy management, circulation loans, reservations, fines, and Excel export Area (`api/v1/library`).
- `MasterData`: [./MasterData/EGM.md](./MasterData/EGM.md) - Module 02 academic years/states, departments, programs, courses, sections, regulations, fee heads, holidays, and Excel bulk import/export (`api/v1/master-data`).
- `Portal`: [./Portal/EGM.md](./Portal/EGM.md) - Module 13 student and parent self-service dashboard, profile correction requests, and Bonafide PDF Area (`api/v1/portal`).
- `Reports`: [./Reports/EGM.md](./Reports/EGM.md) - Module 14 role-restricted Audit Log Viewer, Executive KPIs, NAAC Excel/PDF exports, and DPDP consent/erasure Area (`api/v1/audit`, `api/v1/reports`).
- `Students`: [./Students/EGM.md](./Students/EGM.md) - Module 04 student directory, Student 360 profile, bulk promotion, certificate PDF issuance, and Excel export Area (`api/v1/students`).
- `Timetable`: [./Timetable/EGM.md](./Timetable/EGM.md) - Module 06 section/faculty/room/lab-batch weekly grids, print/PDF export, slots/rooms, and substitute assignments Area (`api/v1/timetable`).
