# CMS.DataAccess/MasterData

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 02 Master Data (`mst` schema), covering institution profile, academic years and lifecycle state transitions, semesters, departments, programs, courses, sections, regulations, grading schemes, fee heads, and holidays.

## Interface
- `[IMasterDataRepository.cs:IMasterDataRepository]` - Repository contract exposing `GetInstitutionProfileAsync`, `UpsertInstitutionProfileAsync`, `ListAcademicYearsAsync`, `UpsertAcademicYearAsync`, `UpdateAcademicYearStateAsync`, `ListSemestersByYearAsync`, `UpsertSemesterAsync`, `ListDepartmentsAsync`, `UpsertDepartmentAsync`, `ListProgramsAsync`, `UpsertProgramAsync`, `ListCoursesAsync`, `UpsertCourseAsync`, `ListSectionsAsync`, `UpsertSectionAsync`, `ListRegulationsAsync`, `UpsertRegulationAsync`, `ListGradingSchemeByRegulationAsync`, `UpsertGradingSchemeEntryAsync`, `ListFeeHeadsAsync`, `UpsertFeeHeadAsync`, `ListHolidaysAsync`, and `UpsertHolidayAsync`.
- `[SqlMasterDataRepository.cs:SqlMasterDataRepository]` - Sealed implementation executing `mst.usp_MST_InstitutionProfile_Get`, `mst.usp_MST_InstitutionProfile_Upsert`, `mst.usp_MST_AcademicYear_List`, `mst.usp_MST_AcademicYear_Upsert`, `mst.usp_MST_AcademicYear_UpdateState`, `mst.usp_MST_Semester_ListByYear`, `mst.usp_MST_Semester_Upsert`, `mst.usp_MST_Department_List`, `mst.usp_MST_Department_Upsert`, `mst.usp_MST_Program_List`, `mst.usp_MST_Program_Upsert`, `mst.usp_MST_Course_List`, `mst.usp_MST_Course_Upsert`, `mst.usp_MST_Section_List`, `mst.usp_MST_Section_Upsert`, `mst.usp_MST_Regulation_List`, `mst.usp_MST_Regulation_Upsert`, `mst.usp_MST_GradingScheme_ListByRegulation`, `mst.usp_MST_GradingScheme_Upsert`, `mst.usp_MST_FeeHead_List`, `mst.usp_MST_FeeHead_Upsert`, `mst.usp_MST_Holiday_List`, and `mst.usp_MST_Holiday_Upsert` via `ISqlHelper`.

## Invariants
- `SqlMasterDataRepository` requires a non-null `ISqlHelper` instance at construction.
- Upsert and state-update methods validate non-null request DTOs via `ArgumentNullException.ThrowIfNull`.
- Date parameters (`StartDate`, `EndDate`, `HolidayDate`) are normalized via `.Date` with `SqlDbType.Date`.
- Decimal parameters enforce explicit precision and scale (`Credits` `(4, 2)`, `GradePoint` `(4, 2)`, percentage thresholds `(5, 2)`).
- Whitespace-only string filters are normalized to `null`.

## Side Effects
- Reads and mutates core institutional, academic calendar, curriculum, regulation, fee-head, and holiday reference tables in the `[mst]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
