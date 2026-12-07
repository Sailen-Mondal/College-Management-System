# CMS.Database/exam/StoredProcedures

## Overview
Implements 16 stored procedures in the `exam` schema covering exam types and cycles CRUD, clash-free date sheet scheduling, 3-tier hall ticket generation/listing, mark entry/locking/moderation, and CBCS course and semester result persistence and publication.

## Interface
- `[usp_EXM_Type_List.sql:exam.usp_EXM_Type_List]` and `[usp_EXM_Type_Upsert.sql:exam.usp_EXM_Type_Upsert]`: Lists active exam types and MERGE-upserts by `TypeCode`.
- `[usp_EXM_Cycle_List.sql:exam.usp_EXM_Cycle_And_Type_List]`, `[usp_EXM_Cycle_Upsert.sql:exam.usp_EXM_Cycle_Upsert]`, and `[usp_EXM_Cycle_Publish.sql:exam.usp_EXM_Cycle_Publish]`: Lists exam cycles (note object name `usp_EXM_Cycle_And_Type_List` in `usp_EXM_Cycle_List.sql`), MERGE-upserts cycles by `CycleCode`, and atomically publishes cycle and semester results.
- `[usp_EXM_DateSheet_List.sql:exam.usp_EXM_DateSheet_List]` and `[usp_EXM_DateSheet_Upsert.sql:exam.usp_EXM_DateSheet_Upsert]`: Lists date sheets and schedules slots with room/invigilator clash checking.
- `[usp_EXM_HallTicket_List.sql:exam.usp_EXM_HallTicket_List]` and `[usp_EXM_HallTicket_Upsert.sql:exam.usp_EXM_HallTicket_Upsert]`: Lists hall tickets and generates `HT-<CycleId>-<EnrolmentNo>` eligibility rows.
- `[usp_EXM_Marks_List.sql:exam.usp_EXM_Marks_List]`, `[usp_EXM_Marks_Upsert.sql:exam.usp_EXM_Marks_Upsert]`, `[usp_EXM_Marks_Lock.sql:exam.usp_EXM_Marks_Lock]`, and `[usp_EXM_Marks_Moderate.sql:exam.usp_EXM_Marks_Moderate]`: Lists marks, upserts marks within bounds if unlocked, locks marks, and records immutable mark moderations.
- `[usp_EXM_CourseResult_List.sql:exam.usp_EXM_CourseResult_List]`, `[usp_EXM_Result_List.sql:exam.usp_EXM_Result_List]`, and `[usp_EXM_Result_Save.sql:exam.usp_EXM_Result_Save]`: Lists course/semester results (with `@PublishedOnly` filter) and MERGE-upserts processed CBCS results.

## Invariants
- All 16 procedures enforce `SET NOCOUNT ON`; all mutating procedures enforce `SET XACT_ABORT ON`.
- `usp_EXM_Cycle_Publish` atomically stamps `ResultsPublished = 1` on `exam.ExamCycles` and `IsPublished = 1` on `exam.StudentSemesterResults` with identical `SYSUTCDATETIME()`.
- `usp_EXM_DateSheet_Upsert` uses `WITH (UPDLOCK, HOLDLOCK)` to detect room or invigilator clashes on `(ExamDate, SessionSlot)` and returns `ResultCode = -2` on clash.
- `usp_EXM_Marks_Upsert` validates marks against `exam.ExamTypes.MaxMarks` (returns `-2` if out of bounds), rejects locked marks (`IsLocked = 1`, returns `-3`), and zeroes marks when `@IsAbsent = 1`; `usp_EXM_Marks_Moderate` returns `0` if missing or `-1` if out of bounds and clears `IsAbsent = 0`.
- `usp_EXM_Cycle_Upsert`, `usp_EXM_Type_Upsert`, and `usp_EXM_Result_Save` use `MERGE` keyed on natural keys (`CycleCode`, `TypeCode`, `(ExamCycleId, StudentId, CourseId)`, and `(ExamCycleId, StudentId)`).

## Side Effects
- Write procedures mutate `exam.ExamTypes`, `exam.ExamCycles`, `exam.ExamDateSheets`, `exam.HallTickets`, `exam.ExamMarks`, `exam.MarkModerations`, `exam.StudentCourseResults`, and `exam.StudentSemesterResults`.
- Read-only SELECT only: `usp_EXM_CourseResult_List`, `usp_EXM_Cycle_And_Type_List`, `usp_EXM_DateSheet_List`, `usp_EXM_HallTicket_List`, `usp_EXM_Marks_List`, `usp_EXM_Result_List`, `usp_EXM_Type_List`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
