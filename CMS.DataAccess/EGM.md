# CMS.DataAccess

## Overview
`CMS.DataAccess` is the `.NET 10` ADO.NET data-access library for the College Management System. It groups the shared `Microsoft.Data.SqlClient` stored-procedure execution engine (`Core`), isolated batch log writing (`Logging`), and module-partitioned SQL repositories (`Admissions`, `Attendance`, `Audit`, `Auth`, `Communication`, `Exams`, `Faculty`, `Fees`, `HostelTransport`, `Library`, `MasterData`, `Portal`, `Reports`, `Students`, and `Timetable`). All database operations execute schema-qualified `usp_<Module>_<Entity>_<Action>` stored procedures with zero ORM or inline SQL dependencies.

## Subdirectories & Boundaries
- Admissions: `./Admissions/EGM.md` - Repository contract (`IAdmissionsRepository`) and ADO.NET implementation (`SqlAdmissionsRepository`) for `[adm].[usp_ADM_*]` cycles, applications, documents, merit slots, and analytics.
- Attendance: `./Attendance/EGM.md` - Repository contract (`IAttendanceRepository`) and TVP-backed ADO.NET implementation (`SqlAttendanceRepository`) for `att.usp_ATT_*` rosters, markings, percentages, cooldown alerts, condonations, and biometric punches.
- Audit: `./Audit/EGM.md` - Audit insertion DTO, `IAuditRepository`, and `SqlAuditRepository` wrapping `audit.usp_AUD_AuditLog_Insert` and `audit.usp_AUD_AuditLog_Search`.
- Auth: `./Auth/EGM.md` - Auth records, `IAuthRepository`, and `SqlAuthRepository` wrapping `auth.usp_AUTH_*` user credentials, sessions, refresh rotation, menus, roles, password resets, and 2FA challenges.
- Communication: `./Communication/EGM.md` - Repository contracts and implementations (`IAcademicEventRepository`, `ICommunicationRepository`, `IHelpdeskRepository`, `IInAppNotificationRepository`, `INoticeRepository`, `IOutboxRepository`) wrapping `comm.usp_COM_*` stored procedures.
- Core: `./Core/EGM.md` - Shared `ISqlHelper` / `SqlHelper` stored-procedure runner, `SqlParameterHelper`, `TvpBuilder`, `DatabaseOptions`, `ISystemHealthRepository`, and `AddCmsDataAccess` DI registration.
- Exams: `./Exams/EGM.md` - Repository contract (`IExamRepository`) and `SqlExamRepository` wrapping `[exam].[usp_EXM_*]` exam types, cycles, date sheets, hall tickets, marks, moderation, and results.
- Faculty: `./Faculty/EGM.md` - Repository contract (`IFacultyRepository`) and `SqlFacultyRepository` wrapping `fac.usp_FAC_*` profiles, subject allocations, leaves, workload, payroll summaries, and feedback.
- Fees: `./Fees/EGM.md` - Repository contract (`IFeeRepository`) and `SqlFeeRepository` wrapping `[fee].[usp_FEE_*]` structures, demands, eligibility, concessions, payments, webhooks, and refunds.
- HostelTransport: `./HostelTransport/EGM.md` - Repository contract (`IHostelTransportRepository`) and `SqlHostelTransportRepository` wrapping `[ht].[usp_HT_*]` hostels, rooms, bed allocations, charges, routes, stops, vehicles, and transport passes.
- Library: `./Library/EGM.md` - Repository contract (`ILibraryRepository`) and `SqlLibraryRepository` wrapping `[lib].[usp_LIB_*]` catalog books, copies, policies, members, loans, reservations, and fines.
- Logging: `./Logging/EGM.md` - Dedicated `ISqlAppLogWriter` and `SqlAppLogWriter` executing `logging.usp_LOG_AppLogs_BulkInsert` via TVP `logging.AppLogTableType` over `LogWriterConnection`.
- MasterData: `./MasterData/EGM.md` - Repository contract (`IMasterDataRepository`) and `SqlMasterDataRepository` wrapping `mst.usp_MST_*` institution profile, academic years, semesters, departments, programs, courses, sections, regulations, grading schemes, fee heads, and holidays.
- Portal: `./Portal/EGM.md` - Repository contract (`IPortalRepository`) and `SqlPortalRepository` wrapping `[sis].[usp_POR_ProfileRequest_*]` student/parent profile update requests.
- Reports: `./Reports/EGM.md` - Repository contract (`IMisAndDpdpRepository`) and `SqlMisAndDpdpRepository` wrapping `[audit].[usp_RPT_*]` MIS/NAAC reports and `[audit].[usp_DPDP_*]` consent/erasure workflows.
- Students: `./Students/EGM.md` - Repository contract (`IStudentRepository`) and `SqlStudentRepository` wrapping `[sis].[usp_SIS_*]` student profiles, admission enrolment, bulk promotion, certificates, and parent-ward mappings.
- Timetable: `./Timetable/EGM.md` - Repository contract (`ITimetableRepository`) and `SqlTimetableRepository` wrapping `tt.usp_TT_*` period slots, rooms, clash-checked schedule entries, and substitute assignments.
