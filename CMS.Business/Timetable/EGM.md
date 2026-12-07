# Timetable (`CMS.Business/Timetable`)

## Overview
Implements Module 06 (Timetable, `FR-TT-01..04`) business contracts and service logic covering period slot and room administration, timetable entry management with 4-way clash detection (faculty, room, section + lab batch A/B/C split, open-elective cohort), section/faculty/room timetable queries, weekly matrix PDF rendering, and substitute faculty discovery/assignment verified against faculty leave and schedule availability.

## Interface
- `[ITimetableService.cs:ITimetableService]`: Public service contract with 17 async methods (`ListPeriodSlotsAsync`, `UpsertPeriodSlotAsync`, `ListRoomsAsync`, `UpsertRoomAsync`, `ListEntriesAsync`, `GetEntryByIdAsync`, `CheckClashesAsync`, `UpsertEntryAsync`, `SetEntryStatusAsync`, `GetSectionTimetableAsync`, `GetFacultyTimetableAsync`, `GetRoomTimetableAsync`, `ExportTimetablePdfAsync`, `ListSubstitutesAsync`, `ListAvailableSubstitutesAsync`, `AssignSubstituteAsync`, `UpdateSubstituteStatusAsync`).
- `[TimetableService.cs:TimetableService]`: Sealed implementation of `ITimetableService` taking `ITimetableRepository`, `IFacultyRepository`, `IPdfDocumentRenderer`, and optional `ICurrentUserContext`, `IAuditService`, and `INotificationDispatcher`.
- Subdirectories: None.

## Invariants
- `[TimetableService.cs:TimetableService]`: Throws `ArgumentNullException` if `repository`, `facultyRepository`, or `pdfRenderer` is null.
- `[TimetableService.cs:UpsertPeriodSlotAsync]`: Enforces `PeriodNumber` in `1..20`, `EndTime > StartTime`, valid `WorkingDaysCsv` (`1..7`, default `"1,2,3,4,5,6"`), and no overlapping time windows among active slots in the same `AcademicYearId` and `ShiftName`.
- `[TimetableService.cs:UpsertRoomAsync]`: Validates `RoomType` in `TimetableEntityConstants.RoomTypes` and `Capacity` in `1..1000`; enforces HOD department ownership when authenticated.
- `[TimetableService.cs:CheckClashesAsync]` / `[TimetableService.cs:UpsertEntryAsync]` / `[TimetableService.cs:SetEntryStatusAsync]`: Enforces active non-break period slot on an allowed working day, active section matching `AcademicYearId`, active faculty profile, active room, `EffectiveTo >= EffectiveFrom`, and 4-way clash exclusion (faculty, room, section + lab batch conflict where `"ALL"` conflicts with any batch, and open-elective `ElectiveGroupCode`), throwing `TimetableClashException` on active entry upsert or reactivation conflicts.
- `[TimetableService.cs:AssignSubstituteAsync]`: Requires active timetable entry, matching ISO day of week within `[EffectiveFrom, EffectiveTo]`, different `SubstituteFacultyId`, `"Approved"` leave on `SubstitutionDate` for original faculty, `"Active"` substitute profile without `"Approved"`/`"HodApproved"` leave, and no regular class or `"Assigned"`/`"Confirmed"` substitute slot clash (`TimetableClashException`).
- Authorization scoping (when authenticated): `HOD` callers are restricted to their `DepartmentId` for rooms, entry edits/status changes, and substitute operations; `FACULTY` callers are restricted to their own `FacultyId` for faculty-filtered entries, faculty timetable, substitute listings, and confirming/completing (not cancelling) their own substitute assignments.
- `[TimetableService.cs:ExportTimetablePdfAsync]`: Restricts `viewType` to `"section"`, `"faculty"`, or `"room"` and `targetId > 0`.

## Side Effects
- Database reads/writes through `ITimetableRepository` and faculty/leave reads through `IFacultyRepository`.
- In-memory PDF rendering via `IPdfDocumentRenderer.RenderDocument` in `ExportTimetablePdfAsync`.
- Audit trail writes via optional `IAuditService.WriteAsync` across period slot, room, timetable entry, PDF export, substitute assignment, and substitute status operations.
- Email outbox queueing via optional `INotificationDispatcher.EnqueueAsync` (`JobType = "TIMETABLE_SUBSTITUTE_ASSIGNED"`, `Channel = "EMAIL"`) in `AssignSubstituteAsync` when substitute email is present.
- In-place normalization/trimming/uppercasing of input properties on `UpsertPeriodSlotRequest`, `UpsertRoomRequest`, `UpsertTimetableEntryRequest`, and `AssignSubstituteRequest`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
