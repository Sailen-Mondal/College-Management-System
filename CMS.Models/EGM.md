# CMS.Models

## Overview
Shared `.NET Standard 2.0` (`LangVersion 12.0`, zero NuGet dependencies) domain transfer object, constant, and exception library consumed across `CMS.DataAccess`, `CMS.Business`, `CMS.Api`, `CMS.Web`, `CMS.Worker`, and `CMS.Tests`. Groups 16 module-scoped and cross-cutting subpackages.

## Subdirectories & Boundaries
- Admissions: `./Admissions/EGM.md` - Admission cycles, applicant submissions, payments, scrutiny stages, merit lists, and analytics DTOs (`FR-ADM-01..08`).
- Attendance: `./Attendance/EGM.md` - Student rosters, period attendance markings, registers, exam eligibility, condonation, and biometric punch DTOs (`FR-ATT-01..06`).
- Audit: `./Audit/EGM.md` - Audit log entry and paginated audit search filter DTOs.
- Auth: `./Auth/EGM.md` - Login, 2FA, password lifecycle, RBAC user/role/permission, session, login history, and menu DTOs.
- Common: `./Common/EGM.md` - `ApiEnvelope<T>`, `ProblemDetailsDto`, pagination primitives, cross-module contracts, and `SecurityConstants`.
- Communication: `./Communication/EGM.md` - Notification templates, outbox jobs, SMS sandbox logs, in-app notifications, helpdesk tickets, notices, and academic events (`FR-COM-01..04`).
- Exams: `./Exams/EGM.md` - Exam types, cycles, date sheets, hall tickets, marks, moderation, results, and analytics DTOs (`FR-EXM-01..08`).
- Faculty: `./Faculty/EGM.md` - Faculty profiles, subject allocations, leave workflows, workload, monthly payroll, and feedback DTOs (`FR-FAC-01..06`).
- Fees: `./Fees/EGM.md` - Fee structures, student demands, concessions, payments, cheque status, gateway webhooks, and refund DTOs (`FR-FEE-01..08`).
- HostelTransport: `./HostelTransport/EGM.md` - Hostels, rooms, bed allocations, monthly hostel billing, transport routes, stops, vehicles, and pass DTOs (`FR-HST-01..02`, `FR-TRN-01..02`).
- Library: `./Library/EGM.md` - Book catalog, copies, borrowing policies, members, circulation loans, reservations, and fines DTOs (`FR-LIB-01..04`).
- MasterData: `./MasterData/EGM.md` - Institution profile, academic year lifecycle states, semesters, departments, programs, courses, sections, regulations, grading schemes, fee heads, holidays, and bulk import DTOs.
- Portal: `./Portal/EGM.md` - Student/parent profile update request DTOs and composite `StudentPortalDashboardDto`.
- Reports: `./Reports/EGM.md` - MIS executive KPI, NAAC program profile, and DPDP consent/erasure DTOs.
- Students: `./Students/EGM.md` - Student profiles, bulk promotion, status updates, certificates, parent-ward linkage, and `Student360Dto`.
- Timetable: `./Timetable/EGM.md` - Period slots, rooms, timetable entries, multi-axis clash results, substitute assignments, and `TimetableClashException`.
