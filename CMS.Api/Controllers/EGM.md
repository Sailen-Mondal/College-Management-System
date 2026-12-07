# CMS.Api Controllers

## Overview
Top-level API controller namespace housing the anonymous system ping endpoint (`SystemHealthController`) and 14 vertical domain controller subdirectories exposing `/api/v1/` REST endpoints and FluentValidation request validators.

## Interface
- `[SystemHealthController.cs:SystemPingResponse]` - DTO exposing `Service`, `Status`, `Environment`, and `TimestampUtc`.
- `[SystemHealthController.cs:SystemHealthController]` - `[ApiController]`, `[Route("api/v1/system")]`; constructor `SystemHealthController(IHostEnvironment environment)`.
- `[SystemHealthController.cs:Ping]` - `[AllowAnonymous]`, `[HttpGet("ping")]`; returns HTTP 200 `ApiEnvelope<SystemPingResponse>`.
- `Admissions`: [./Admissions/EGM.md](./Admissions/EGM.md) - Module 03 Admissions cycles, applications, document upload, payment recording, scrutiny stages, merit list, and analytics.
- `Attendance`: [./Attendance/EGM.md](./Attendance/EGM.md) - Module 07 Attendance capture, rosters, shortage/register reports, exam eligibility, condonations, and biometric imports.
- `Auth`: [./Auth/EGM.md](./Auth/EGM.md) - Authentication, 2FA OTP, token refresh, password lifecycle, sessions, RBAC menu, and admin user/role management.
- `Communication`: [./Communication/EGM.md](./Communication/EGM.md) - Module 12 templates, outbox/SMS sandbox, notices, in-app notifications, academic events, helpdesk, and optional embedded outbox service.
- `Exams`: [./Exams/EGM.md](./Exams/EGM.md) - Module 08 exam types/cycles, clash-checked date sheets, hall tickets, marks import/lock/moderation, result publishing, and grade cards.
- `Faculty`: [./Faculty/EGM.md](./Faculty/EGM.md) - Module 05 faculty directory, profiles, subject allocations, leave workflow, workload, payroll export, and student feedback.
- `Fees`: [./Fees/EGM.md](./Fees/EGM.md) - Module 09 fee structures, demand generation, eligibility, concessions, payments, receipts, Razorpay webhook, and Excel/Tally exports.
- `HostelTransport`: [./HostelTransport/EGM.md](./HostelTransport/EGM.md) - Module 11 hostels, rooms, bed allocations, monthly charges, transport routes, stops, vehicles, and passes.
- `Library`: [./Library/EGM.md](./Library/EGM.md) - Module 10 book catalogue/export, copies, borrowing policies, members, loans, reservations, and fines.
- `MasterData`: [./MasterData/EGM.md](./MasterData/EGM.md) - Module 02 institution profile, academic years/state transitions, semesters, departments, programs, courses, sections, regulations, grading, fee heads, holidays, and Excel bulk import/export.
- `Portal`: [./Portal/EGM.md](./Portal/EGM.md) - Module 13 student/parent portal dashboards and profile update request workflows.
- `Reports`: [./Reports/EGM.md](./Reports/EGM.md) - Audit log search (`api/v1/audit`) and Module 14 MIS KPIs, NAAC reports/exports, and DPDP consent/erasure endpoints.
- `Students`: [./Students/EGM.md](./Students/EGM.md) - Module 04 student directory/360 views, bulk promotion, status updates, certificates, parent-ward linking, and Excel export.
- `Timetable`: [./Timetable/EGM.md](./Timetable/EGM.md) - Module 06 period slots, rooms, clash-checked entries, section/faculty/room views, PDF export, and substitute assignments.

## Invariants
- `SystemHealthController` constructor guards `environment` with `ArgumentNullException.ThrowIfNull`.
- `Ping` allows anonymous access and returns `ApiEnvelope<SystemPingResponse>.Ok` with `Service = "CMS.Api"`, `Status = "Ok"`, `Environment = _environment.EnvironmentName`, and UTC timestamp.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- None in `SystemHealthController.cs` (child module controllers delegate to their respective `CMS.Business` services).

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
