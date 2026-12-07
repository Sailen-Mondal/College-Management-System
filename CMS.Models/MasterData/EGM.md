# CMS.Models.MasterData

## Overview
Defines dependency-free DTOs, upsert contracts, bulk import result models, and static domain constants for Module 02 Master Data, covering institution profile, academic years and semesters, departments, programs, courses, sections, academic regulations, grading schemes, fee heads, and holidays.

## Interface
- `[MasterDataDtos.cs:AcademicYearLifecycleStates]`: Lifecycle state constants `Draft`, `AdmissionsOpen`, `AcademicActive`, `Closing`, `Archived`, plus `All` array.
- `[MasterDataDtos.cs:MasterEntityConstants]`: Static arrays `DegreeLevels` (`UG`, `PG`, `DIPLOMA`, `PHD`), `CourseTypes` (`Theory`, `Lab`, `Project`, `Elective`), `FeeHeadCategories` (`Tuition`, `Exam`, `Hostel`, `Transport`, `Library`, `Misc`), `HolidayTypes` (`National`, `State`, `Institutional`, `ExamBreak`), and `BulkImportEntities` (`departments`, `programs`, `courses`, `fee-heads`, `holidays`).
- `[MasterDataDtos.cs:InstitutionProfileDto]` and `[MasterDataDtos.cs:UpsertInstitutionProfileRequest]`: Institution metadata with Indian locale defaults (`DefaultCurrency = "INR"`, `DateDisplayFormat = "dd-MMM-yyyy"`).
- `[MasterDataDtos.cs:AcademicYearDto]`, `UpsertAcademicYearRequest`, `UpdateAcademicYearStateRequest`, `SemesterDto`, `UpsertSemesterRequest`: Academic year lifecycle and semester configuration contracts.
- `[MasterDataDtos.cs:DepartmentDto]`, `UpsertDepartmentRequest`, `ProgramDto`, `UpsertProgramRequest`, `CourseDto`, `UpsertCourseRequest`, `SectionDto`, `UpsertSectionRequest`: Organizational hierarchy and curriculum contracts.
- `[MasterDataDtos.cs:RegulationDto]`, `UpsertRegulationRequest`, `GradingSchemeEntryDto`, `UpsertGradingSchemeEntryRequest`: Attendance threshold (`75m` / `65m`), pass minimum (`40m`), and grade-point mapping contracts.
- `[MasterDataDtos.cs:FeeHeadDto]`, `UpsertFeeHeadRequest`, `HolidayDto`, `UpsertHolidayRequest`: Fee head master and academic holiday calendar contracts.
- `[MasterDataDtos.cs:MasterBulkImportRowErrorDto]` and `[MasterDataDtos.cs:MasterBulkImportResultDto]`: Row-level error reporting and summary counts for master data bulk imports.

## Invariants
- None (pure dependency-free POCOs and static constant definitions; no runtime validation attributes or state-transition enforcement methods).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
