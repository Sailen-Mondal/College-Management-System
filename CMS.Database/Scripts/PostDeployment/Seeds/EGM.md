# CMS.Database/Scripts/PostDeployment/Seeds

## Overview
Contains 14 idempotent SQLCMD seed scripts executed sequentially by `Script.PostDeployment.sql` to populate canonical RBAC roles, permissions, navigation menus, and non-prod Indian academic demo datasets across all 14 ERP modules.

## Interface
- `[01_Auth_Seed.sql:auth.Roles,auth.Permissions,auth.RolePermissions,auth.MenuItems,auth.Users,auth.UserRoles]`: Seeds 11 RBAC roles, 32 permissions, role-permission mappings, 14 top-level menu items, and 7 demo Indian user accounts.
- `[02_MasterData_Seed.sql:mst.*]`: Seeds `InstitutionProfile` (`VITM-KOL`, `INR`, `dd-MMM-yyyy`), `AcademicYears` (`2026-27`, `2027-28`), `Semesters`, `Holidays`, `Departments`, `Programs`, `Regulations`, `GradingSchemeEntries`, `Courses`, `Sections`, and `FeeHeads`.
- `[03_Admissions_Seed.sql:adm.AdmissionCycles,adm.Applications]`: Seeds 1 admission cycle (`ADM-2026-CSE`) and 4 sample applications.
- `[04_SIS_Seed.sql:sis.Students,auth.Users,sis.ParentStudentMap,sis.CertificateRequests]`: Seeds 7 students (`1001..1007` via `IDENTITY_INSERT`), links `student.sneha` to `StudentId = 1004`, maps parent user if present, and seeds 1 Bonafide certificate.
- `[05_Faculty_Seed.sql:fac.*,auth.Users]`: Seeds 5 `LeaveTypes`, 5 `FacultyProfiles`, 5 `SubjectAllocations`, 3 `FacultyFeedback` rows, 25 `LeaveBalances`, 2 `FacultyLeaveRequests`, and links `faculty.amit` to `FAC-CSE-001`.
- `[06_Timetable_Seed.sql:tt.PeriodSlots,tt.Rooms,tt.TimetableEntries,tt.TimetableSubstitutes]`: Seeds 8 global `PeriodSlots`, 6 `Rooms`, 15 `TimetableEntries`, and 1 `TimetableSubstitutes` assignment.
- `[07_Attendance_Seed.sql:att.*]`: Seeds 7 `StudentRosters`, 4 `AttendanceSessions`, 20 `AttendanceRecords`, and 1 `Pending` `CondonationRequest`.
- `[08_Exams_Seed.sql:exam.*]`: Seeds 4 `ExamTypes`, 1 `ExamCycle` (`DEC-2026-SEM1`), 1 `ExamDateSheet`, and 3 `ExamMarks`.
- `[09_Fees_Seed.sql:fee.*]`: Seeds 2 `FeeStructures`, executes `fee.usp_FEE_Demand_GenerateForTerm`, marks Students `1001..1002` `Paid`, and inserts 1 cleared `FeePayment`.
- `[10_Library_Seed.sql:lib.*]`: Seeds 3 `BorrowingPolicies`, 5 `Books`, 7 `BookCopies`, 4 `LibraryMembers`, 1 active `BookLoan`, and 1 pending `BookReservation`.
- `[11_HostelTransport_Seed.sql:ht.*]`: Seeds 2 `Hostels`, 3 `HostelRooms`, 2 `HostelAllocations`, 2 `TransportRoutes`, 3 `TransportStops`, 2 `TransportVehicles`, and 1 `TransportAllocation`.
- `[12_Communication_Seed.sql:comm.*]`: Seeds 8 `NotificationTemplates`, 3 `Notices`, 5 `NoticeTargets`, 4 `AcademicEvents`, 2 `HelpdeskTickets`, 3 `HelpdeskTicketComments`, and 2 `InAppNotifications`.
- `[13_Portal_Menu_Seed.sql:sis.ProfileUpdateRequests]`: Seeds 1 `Pending` `ProfileUpdateRequest` for Student `1001` (contains no menu inserts).
- `[14_ReportsAudit_Menu_Seed.sql:auth.MenuItems,audit.DpdpConsentRecords]`: Upserts 2 `RPT` submenu items (`RequiredPermissionCode = 'RPT.AUDIT.VIEW'`) and 1 `DpdpConsentRecord`.

## Invariants
- All 14 scripts are idempotent via `MERGE` or `IF NOT EXISTS` guards.
- Scripts `02..14` resolve parent IDs dynamically and skip dependent blocks if prerequisites are absent.
- `04_SIS_Seed.sql` toggles `SET IDENTITY_INSERT [sis].[Students] ON` and immediately resets it `OFF`; `09_Fees_Seed.sql` preserves pending dues on other students for hall ticket eligibility verification; `11_HostelTransport_Seed.sql` guards capacity limits before incrementing occupancy.

## Side Effects
- Inserts/updates reference and non-prod Indian demo seed rows across all 14 database schemas and emits `PRINT` progress messages.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
