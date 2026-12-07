# Timetable Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 06 Timetable Management, exposing period slots, rooms, timetable entries, clash checking, section/faculty/room timetable views, PDF export, and substitute teacher assignments.

## Interface
- `[TimetableController.cs:TimetableController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/timetable")]`; constructor `TimetableController(ITimetableService service, IServiceProvider serviceProvider)`.
- `[TimetableController.cs:ListPeriodSlots]` / `UpsertPeriodSlot` - `GET` / `POST periods` (`RequireTimetableRead` / `RequireTimetableConfigManage`).
- `[TimetableController.cs:ListRooms]` / `UpsertRoom` - `GET` / `POST rooms` (`RequireTimetableRead` / `RequireTimetableConfigManage`).
- `[TimetableController.cs:ListEntries]` / `GetEntry` / `CheckClashes` / `UpsertEntry` / `SetEntryStatus` - `GET entries`, `GET entries/{entryId:long}`, `POST entries/check-clashes`, `POST entries`, `PATCH entries/{entryId:long}/status` (`RequireTimetableRead` / `RequireTimetableScheduleManage`).
- `[TimetableController.cs:GetSectionTimetable]` / `GetFacultyTimetable` / `GetRoomTimetable` / `ExportPdf` - `GET sections/{sectionId:long}`, `GET faculty/{facultyId:long}`, `GET rooms/{roomId:long}`, `GET export/pdf` (`RequireTimetableRead` or `RequireTimetableStaffRead` for faculty).
- `[TimetableController.cs:ListSubstitutes]` / `ListAvailableSubstitutes` / `AssignSubstitute` / `UpdateSubstituteStatus` - `GET substitutes`, `GET substitutes/available`, `POST substitutes`, `PATCH substitutes/{substituteAssignmentId:long}/status` (`RequireTimetableSubstituteRead` / `RequireTimetableScheduleManage`).
- `[TimetableValidators.cs:UpsertPeriodSlotValidator]` - `AbstractValidator<UpsertPeriodSlotRequest>`.
- `[TimetableValidators.cs:UpsertRoomValidator]` - `AbstractValidator<UpsertRoomRequest>`.
- `[TimetableValidators.cs:UpsertTimetableEntryValidator]` - `AbstractValidator<UpsertTimetableEntryRequest>`.
- `[TimetableValidators.cs:AssignSubstituteValidator]` - `AbstractValidator<AssignSubstituteRequest>`.
- `[TimetableValidators.cs:UpdateSubstituteStatusValidator]` - `AbstractValidator<UpdateSubstituteStatusRequest>`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` plus action-level policies (`RequireTimetableRead`, `RequireTimetableStaffRead`, `RequireTimetableConfigManage`, `RequireTimetableScheduleManage`, `RequireTimetableSubstituteRead`).
- `ValidateAsync<T>` resolves optional `IValidator<T>` from `IServiceProvider` and runs `ValidateAndThrowAsync` on `UpsertPeriodSlot`, `UpsertRoom`, `CheckClashes`, `UpsertEntry`, `AssignSubstitute`, and `UpdateSubstituteStatus` (not called on `SetEntryStatus`).
- `TimetableClashException` (on `UpsertEntry`, `SetEntryStatus`, `AssignSubstitute`) returns HTTP 409 Conflict with `ProblemDetailsDto` (`Type = "https://httpstatuses.com/409"`, `Errors` grouped case-insensitively by `ClashType`); `InvalidOperationException` on mutations also returns HTTP 409 Conflict via `ApiEnvelope<T>.Fail`.
- `ListPeriodSlots` defaults `includeBreaks = true`; `ListEntries` defaults `activeOnly = true`.
- `ExportPdf` returns `application/pdf` named `cms-timetable-{safeView}-{targetId}.pdf` (defaulting `safeView` to `"section"` when blank).
- `TimetableValidators` enforce `PeriodNumber` (1..20), `EndTime > StartTime`, `Capacity` (1..1000), `SemesterNumber` (1..12), `DayOfWeek` (1..7), `EffectiveTo >= EffectiveFrom`, `TimetableEntityConstants.RoomTypes`/`SessionTypes`/`LabBatchCodes`, and substitute status in `{"Confirmed", "Completed", "Cancelled"}`.

## Side Effects
- Delegates all timetable slot, room, entry, clash check, PDF rendering, and substitution operations to `ITimetableService`.
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
