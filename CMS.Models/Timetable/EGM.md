# CMS.Models.Timetable

## Overview
Defines dependency-free DTOs, request contracts, domain constants, day-of-week formatting helpers, and a custom clash exception for Module 06 Timetable scheduling, covering period slots, rooms, timetable entries, multi-axis clash detection, and substitute faculty assignments.

## Interface
- `[TimetableDtos.cs:TimetableEntityConstants]`: Static arrays (`RoomTypes`, `SessionTypes`, `LabBatchCodes`, `SubstituteStatuses`, `PdfViewTypes`), clash code constants (`ClashFaculty`, `ClashRoom`, `ClashSectionBatch`, `ClashElectiveCohort`, `ClashSubstituteSlot`), and helpers `GetDayName(int dayOfWeek)` / `GetShortDayName(int dayOfWeek)`.
- `[TimetableDtos.cs:PeriodSlotDto]` and `[TimetableDtos.cs:UpsertPeriodSlotRequest]`: Daily period slot timing contracts (`ShiftName = "Day"`, `WorkingDaysCsv = "1,2,3,4,5,6"`).
- `[TimetableDtos.cs:RoomDto]` and `[TimetableDtos.cs:UpsertRoomRequest]`: Classroom and lab inventory contracts (`RoomType = "Classroom"`, `Capacity = 60`).
- `[TimetableDtos.cs:SectionLookupDto]`, `[TimetableDtos.cs:TimetableEntryDto]`, `[TimetableDtos.cs:UpsertTimetableEntryRequest]`, and `[TimetableDtos.cs:UpdateTimetableEntryStatusRequest]`: Section lookup and timetable entry scheduling contracts (`DayName` computed via `TimetableEntityConstants.GetDayName`).
- `[TimetableDtos.cs:TimetableClashItemDto]` and `[TimetableDtos.cs:TimetableClashCheckResultDto]`: Clash detection response contracts (`HasClashes`, `Clashes`).
- `[TimetableDtos.cs:TimetableSubstituteDto]`, `AssignSubstituteRequest`, `UpdateSubstituteStatusRequest`, `AvailableSubstituteDto`: Substitute faculty assignment and availability lookup contracts.
- `[TimetableExceptions.cs:TimetableClashException]`: Sealed `InvalidOperationException` carrying `IReadOnlyList<TimetableClashItemDto> Clashes`.

## Invariants
- `[TimetableExceptions.cs:TimetableClashException]`: guarantees `Clashes` is non-null by defaulting null arguments to `Array.Empty<TimetableClashItemDto>()`.
- `[TimetableDtos.cs:TimetableEntryDto.DayName]`: dynamically computed from `DayOfWeek` via `TimetableEntityConstants.GetDayName(DayOfWeek)`.
- `[TimetableDtos.cs:TimetableEntityConstants]`: `GetDayName` and `GetShortDayName` map `1..7` to Monday..Sunday (or `"Mon"`..`"Sun"`) and fall back to `"Day " + dayOfWeek` / `"D" + dayOfWeek` for other integers.

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
