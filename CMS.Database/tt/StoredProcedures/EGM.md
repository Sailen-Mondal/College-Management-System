# CMS.Database/tt/StoredProcedures

## Overview
Implements 14 stored procedures in the `tt` schema for period slot and room CRUD/listing, section lookups, 4-way clash-checked timetable scheduling and activation, available substitute discovery, and leave-verified substitute assignment and lifecycle transitions.

## Interface
- `[usp_TT_PeriodSlot_List.sql:tt.usp_TT_PeriodSlot_List]` and `[usp_TT_PeriodSlot_Upsert.sql:tt.usp_TT_PeriodSlot_Upsert]`: Lists and upserts period slots with overlap validation.
- `[usp_TT_Room_List.sql:tt.usp_TT_Room_List]`, `[usp_TT_Room_Upsert.sql:tt.usp_TT_Room_Upsert]`, and `[usp_TT_SectionLookup_GetById.sql:tt.usp_TT_SectionLookup_GetById]`: Lists/upserts campus rooms and fetches section metadata.
- `[usp_TT_TimetableEntry_GetById.sql:tt.usp_TT_TimetableEntry_GetById]`, `[usp_TT_TimetableEntry_List.sql:tt.usp_TT_TimetableEntry_List]`, `[usp_TT_TimetableEntry_Upsert.sql:tt.usp_TT_TimetableEntry_Upsert]`, and `[usp_TT_TimetableEntry_SetStatus.sql:tt.usp_TT_TimetableEntry_SetStatus]`: Timetable entry retrieval, listing, and 4-way clash-checked upsert/activation.
- `[usp_TT_AvailableSubstitutes_List.sql:tt.usp_TT_AvailableSubstitutes_List]`, `[usp_TT_Substitute_Assign.sql:tt.usp_TT_Substitute_Assign]`, `[usp_TT_Substitute_GetById.sql:tt.usp_TT_Substitute_GetById]`, `[usp_TT_Substitute_List.sql:tt.usp_TT_Substitute_List]`, and `[usp_TT_Substitute_UpdateStatus.sql:tt.usp_TT_Substitute_UpdateStatus]`: Available substitute discovery, leave-backed assignment, retrieval/listing, and status transitions.

## Invariants
- All 14 procedures enforce `SET NOCOUNT ON`; all mutating procedures enforce `SET XACT_ABORT ON` (and explicit `BEGIN TRAN` + `UPDLOCK, HOLDLOCK` on all except `usp_TT_Room_Upsert`).
- `usp_TT_TimetableEntry_Upsert` and `usp_TT_TimetableEntry_SetStatus` enforce 4-way clash checks when `IsActive = 1` across overlapping slot times and effective dates: Faculty (`50111`), Room (`50112`), Section/LabBatch (`50113`), and ElectiveGroupCode (`50114`).
- `usp_TT_TimetableEntry_Upsert` rejects break slots (`IsBreak = 1`) and non-working days (`50106`), and validates all active master/faculty/room references (`50105`).
- `usp_TT_Substitute_Assign` verifies active entry (`50120`), matching schedule date/ISO day (`50121`), approved original faculty leave (`50122`), active non-self substitute (`50123`), no substitute leave (`50124`) or regular/substitute slot clash (`50125`/`50126`), and no existing non-cancelled substitute (`50127`).
- `usp_TT_Substitute_UpdateStatus` restricts transitions to `Confirmed`, `Completed`, or `Cancelled` and forbids modifying `Cancelled` or `Completed` records (`50127`).

## Side Effects
- Mutates `tt.PeriodSlots`, `tt.Rooms`, `tt.TimetableEntries`, and `tt.TimetableSubstitutes` in write procedures.
- Read-only SELECT only: `usp_TT_AvailableSubstitutes_List`, `usp_TT_PeriodSlot_List`, `usp_TT_Room_List`, `usp_TT_SectionLookup_GetById`, `usp_TT_Substitute_GetById`, `usp_TT_Substitute_List`, `usp_TT_TimetableEntry_GetById`, `usp_TT_TimetableEntry_List`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
