# CMS.Database/mst/StoredProcedures

## Overview
Implements 23 stored procedures in the `mst` schema providing List/Get and idempotent Upsert/UpdateState operations across all 11 master-data entities.

## Interface
- `[usp_MST_AcademicYear_List.sql:mst.usp_MST_AcademicYear_List]`, `[usp_MST_AcademicYear_Upsert.sql:mst.usp_MST_AcademicYear_Upsert]`, `[usp_MST_AcademicYear_UpdateState.sql:mst.usp_MST_AcademicYear_UpdateState]`: Lists years, upserts by `AcademicYearId`/`YearCode`, and transitions `LifecycleState` and `IsCurrentDefault`.
- `[usp_MST_InstitutionProfile_Get.sql:mst.usp_MST_InstitutionProfile_Get]` and `[usp_MST_InstitutionProfile_Upsert.sql:mst.usp_MST_InstitutionProfile_Upsert]`: Reads and upserts the singleton `InstitutionProfile` row.
- `[usp_MST_Department_List.sql:mst.usp_MST_Department_List]` and `[usp_MST_Department_Upsert.sql:mst.usp_MST_Department_Upsert]`: Department listing and upsert.
- `[usp_MST_Program_List.sql:mst.usp_MST_Program_List]` and `[usp_MST_Program_Upsert.sql:mst.usp_MST_Program_Upsert]`: Program listing and upsert.
- `[usp_MST_Regulation_List.sql:mst.usp_MST_Regulation_List]` and `[usp_MST_Regulation_Upsert.sql:mst.usp_MST_Regulation_Upsert]`: Regulation listing and upsert.
- `[usp_MST_GradingScheme_ListByRegulation.sql:mst.usp_MST_GradingScheme_ListByRegulation]` and `[usp_MST_GradingScheme_Upsert.sql:mst.usp_MST_GradingScheme_Upsert]`: Regulation grading band listing and upsert.
- `[usp_MST_Course_List.sql:mst.usp_MST_Course_List]` and `[usp_MST_Course_Upsert.sql:mst.usp_MST_Course_Upsert]`: Course listing and upsert.
- `[usp_MST_Semester_ListByYear.sql:mst.usp_MST_Semester_ListByYear]` and `[usp_MST_Semester_Upsert.sql:mst.usp_MST_Semester_Upsert]`: Semester listing and upsert.
- `[usp_MST_Section_List.sql:mst.usp_MST_Section_List]` and `[usp_MST_Section_Upsert.sql:mst.usp_MST_Section_Upsert]`: Section listing and upsert.
- `[usp_MST_FeeHead_List.sql:mst.usp_MST_FeeHead_List]` and `[usp_MST_FeeHead_Upsert.sql:mst.usp_MST_FeeHead_Upsert]`: Fee head listing and upsert.
- `[usp_MST_Holiday_List.sql:mst.usp_MST_Holiday_List]` and `[usp_MST_Holiday_Upsert.sql:mst.usp_MST_Holiday_Upsert]`: Holiday listing and upsert.

## Invariants
- All 23 procedures enforce `SET NOCOUNT ON`; all 12 write procedures enforce `SET XACT_ABORT ON`.
- `usp_MST_AcademicYear_UpdateState` and `usp_MST_AcademicYear_Upsert` execute in `BEGIN TRAN / COMMIT TRAN` and clear `IsCurrentDefault = 1` on prior rows before setting a new default year to preserve `IX_mst_AcademicYears_SingleDefault`.
- All entity upserts (except `InstitutionProfile`) look up existing records by natural business keys when the surrogate ID parameter is `NULL` for idempotency.
- `usp_MST_InstitutionProfile_Upsert` targets `TOP (1) ORDER BY InstitutionId ASC`, preserves existing `LogoRelativePath` via `ISNULL`, and defaults currency/date format to `'INR'` and `'dd-MMM-yyyy'`.

## Side Effects
- Mutates `mst.AcademicYears`, `mst.InstitutionProfile`, `mst.Departments`, `mst.Programs`, `mst.Regulations`, `mst.GradingSchemeEntries`, `mst.Courses`, `mst.Semesters`, `mst.Sections`, `mst.FeeHeads`, and `mst.Holidays` in their respective write procedures.
- Read-only SELECT only: all 11 `*_List` and `*_Get` procedures.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
