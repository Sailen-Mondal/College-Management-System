# CMS.Database/tt/Tables

## Overview
Defines the relational tables for the timetable management (`tt`) schema, covering period slots, campus rooms and labs, weekly class/lab/elective timetable entries, and date-specific substitute faculty assignments.

## Interface
- `[PeriodSlots.sql:tt.PeriodSlots]`: Global or academic-year period and break slots (`PeriodSlotId` PK, `AcademicYearId`, `SlotCode`, `ShiftName`, `PeriodNumber`, `StartTime`, `EndTime`, `IsBreak`, `WorkingDaysCsv`, `IsActive`; filtered unique indexes `UX_tt_PeriodSlots_GlobalCode`, `UX_tt_PeriodSlots_YearCode`).
- `[Rooms.sql:tt.Rooms]`: Classrooms, labs, and halls (`RoomId` PK, `DepartmentId`, `RoomCode` UQ, `RoomName`, `BuildingName`, `RoomType`, `Capacity`, `HasProjector`, `HasComputers`, `IsActive`).
- `[TimetableEntries.sql:tt.TimetableEntries]`: Weekly timetable slots (`TimetableEntryId` PK, `AcademicYearId`, `SemesterId`, `SemesterNumber`, `SectionId`, `CourseId`, `FacultyId`, `RoomId`, `PeriodSlotId`, `DayOfWeek`, `SessionType`, `LabBatchCode`, `ElectiveGroupCode`, `EffectiveFrom`, `EffectiveTo`, `IsActive`; indexes `IX_tt_TimetableEntries_ClashLookup`, `IX_tt_TimetableEntries_SectionView`, `IX_tt_TimetableEntries_FacultyView`).
- `[TimetableSubstitutes.sql:tt.TimetableSubstitutes]`: Date-specific substitute faculty assignments (`SubstituteAssignmentId` PK, `TimetableEntryId`, `LeaveRequestId`, `SubstitutionDate`, `OriginalFacultyId`, `SubstituteFacultyId`, `Status`; filtered unique `UX_tt_TimetableSubstitutes_EntryDate_Active`).

## Invariants
- `tt.PeriodSlots` enforces `PeriodNumber BETWEEN 1 AND 20`, `EndTime > StartTime`, and unique `SlotCode` within global (`AcademicYearId IS NULL`) or per-year scope.
- `tt.Rooms` enforces `UQ_tt_Rooms_RoomCode`, `RoomType IN ('Classroom','Lab','SeminarHall','DrawingHall','Auditorium')`, and `Capacity BETWEEN 1 AND 1000`.
- `tt.TimetableEntries` enforces `SemesterNumber 1..12`, `DayOfWeek 1..7`, `SessionType IN ('Theory','Lab','Tutorial','Elective','Project')`, `LabBatchCode IN ('ALL','A','B','C')`, and `EffectiveTo >= EffectiveFrom`.
- `tt.TimetableSubstitutes` enforces `SubstituteFacultyId <> OriginalFacultyId`, `Status IN ('Assigned','Confirmed','Completed','Cancelled')`, and at most one active (non-`Cancelled`) substitute per `(TimetableEntryId, SubstitutionDate)` via `UX_tt_TimetableSubstitutes_EntryDate_Active`.

## Side Effects
- Static DDL definitions creating 4 `[tt]` schema tables, constraints, defaults, and filtered/nonclustered indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
