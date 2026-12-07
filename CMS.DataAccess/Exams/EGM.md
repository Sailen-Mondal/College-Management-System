# CMS.DataAccess/Exams

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 08 Examinations and Results (`exam` schema), covering exam types, cycles, date sheets, hall tickets, mark entry, mark locking, moderation, course/semester results, and result publishing.

## Interface
- `[IExamRepository.cs:IExamRepository]` - Repository contract exposing `ListTypesAsync`, `UpsertTypeAsync`, `ListCyclesAsync`, `UpsertCycleAsync`, `ListDateSheetAsync`, `UpsertDateSheetAsync`, `ListHallTicketsAsync`, `SaveHallTicketAsync`, `ListMarksAsync`, `UpsertMarkAsync`, `LockMarksAsync`, `ModerateMarkAsync`, `SaveCourseAndSemesterResultAsync`, `ListSemesterResultsAsync`, `ListCourseResultsAsync`, and `PublishCycleResultsAsync`.
- `[SqlExamRepository.cs:SqlExamRepository]` - Sealed implementation executing `[exam].[usp_EXM_Type_List]`, `[exam].[usp_EXM_Type_Upsert]`, `[exam].[usp_EXM_Cycle_And_Type_List]`, `[exam].[usp_EXM_Cycle_Upsert]`, `[exam].[usp_EXM_DateSheet_List]`, `[exam].[usp_EXM_DateSheet_Upsert]`, `[exam].[usp_EXM_HallTicket_List]`, `[exam].[usp_EXM_HallTicket_Upsert]`, `[exam].[usp_EXM_Marks_List]`, `[exam].[usp_EXM_Marks_Upsert]`, `[exam].[usp_EXM_Marks_Lock]`, `[exam].[usp_EXM_Marks_Moderate]`, `[exam].[usp_EXM_Result_Save]`, `[exam].[usp_EXM_Result_List]`, `[exam].[usp_EXM_CourseResult_List]`, and `[exam].[usp_EXM_Cycle_Publish]` via `ISqlHelper`.

## Invariants
- `SqlExamRepository` requires a non-null `ISqlHelper` instance at construction.
- Write methods (`UpsertTypeAsync`, `UpsertCycleAsync`, `UpsertDateSheetAsync`, `UpsertMarkAsync`, `LockMarksAsync`, `SaveCourseAndSemesterResultAsync`) guard against null arguments via `ArgumentNullException.ThrowIfNull`.
- Date inputs (`StartDate`, `EndDate`, `ExamDate`) are normalized via `.Date` and bound as `SqlDbType.Date`.
- `UpsertDateSheetAsync` returns `ResultCode = -1` if the stored procedure returns no row.

## Side Effects
- Reads and mutates exam definitions, schedules, hall tickets, student marks, lock flags, moderation records, and published SGPA/CGPA results in the `[exam]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
