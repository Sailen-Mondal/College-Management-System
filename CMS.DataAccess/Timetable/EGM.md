# CMS.DataAccess/Timetable

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 06 Timetable & Scheduling (`tt` schema), covering period slots, rooms, section lookups, conflict-checked timetable entries, and substitute faculty assignments.

## Interface
- `[ITimetableRepository.cs:ITimetableRepository]` - Repository contract exposing `ListPeriodSlotsAsync`, `UpsertPeriodSlotAsync`, `ListRoomsAsync`, `UpsertRoomAsync`, `GetSectionLookupAsync`, `ListEntriesAsync`, `GetEntryByIdAsync`, `UpsertEntryAsync`, `SetEntryStatusAsync`, `ListSubstitutesAsync`, `GetSubstituteByIdAsync`, `AssignSubstituteAsync`, `UpdateSubstituteStatusAsync`, and `ListAvailableSubstitutesAsync`.
- `[SqlTimetableRepository.cs:SqlTimetableRepository]` - Sealed implementation executing `tt.usp_TT_PeriodSlot_List`, `tt.usp_TT_PeriodSlot_Upsert`, `tt.usp_TT_Room_List`, `tt.usp_TT_Room_Upsert`, `tt.usp_TT_SectionLookup_GetById`, `tt.usp_TT_TimetableEntry_List`, `tt.usp_TT_TimetableEntry_GetById`, `tt.usp_TT_TimetableEntry_Upsert`, `tt.usp_TT_TimetableEntry_SetStatus`, `tt.usp_TT_Substitute_List`, `tt.usp_TT_Substitute_GetById`, `tt.usp_TT_Substitute_Assign`, `tt.usp_TT_Substitute_UpdateStatus`, and `tt.usp_TT_AvailableSubstitutes_List` via `ISqlHelper`.

## Invariants
- `SqlTimetableRepository` requires a non-null `ISqlHelper` instance at construction.
- `TranslateSqlException` maps clash error codes to `TimetableClashException` (`50111` faculty, `50112` room, `50113` section/batch, `50114` elective cohort, `50125`/`50126` substitute slot), `50120`/`50129` -> `KeyNotFoundException`, `{50101, 50102, 50105, 50106, 50121, 50123}` -> `ArgumentException`, and `50100..50199` or unique-key errors `2601`/`2627` -> `InvalidOperationException`.
- `DayOfWeek` is bound as `SqlDbType.TinyInt`, `StartTime`/`EndTime` as `SqlDbType.Time` (scale `0`), and `EffectiveFrom`/`EffectiveTo`/`FromDate`/`ToDate`/`SubstitutionDate` as `SqlDbType.Date`.
- Whitespace-only filter strings are normalized to `null`.

## Side Effects
- Reads and mutates period slots, rooms, timetable schedule entries, and substitute faculty assignments in the `[tt]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
