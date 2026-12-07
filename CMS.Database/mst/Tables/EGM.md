# CMS.Database/mst/Tables

## Overview
Defines the 11 core master-data tables in the `mst` schema covering institution profile, academic years and semesters, holidays, departments, programs, regulations, CBCS grading schemes, courses, sections, and fee heads.

## Interface
- `[InstitutionProfile.sql:mst.InstitutionProfile]`: Singleton institution branding and regional defaults (`InstitutionId` PK, `InstitutionCode` UQ, `DefaultCurrency` default `'INR'`, `DateDisplayFormat` default `'dd-MMM-yyyy'`).
- `[AcademicYears.sql:mst.AcademicYears]`: Concurrent academic year lifecycle table (`AcademicYearId` PK, `YearCode` UQ, `StartDate`, `EndDate`, `LifecycleState`, `IsCurrentDefault`; filtered UQ `IX_mst_AcademicYears_SingleDefault`).
- `[Semesters.sql:mst.Semesters]`: Academic year semester definitions (`SemesterId` PK, `AcademicYearId`, `SemesterNumber`, `StartDate`, `EndDate`, `IsActive`).
- `[Holidays.sql:mst.Holidays]`: Academic calendar holidays (`HolidayId` PK, `AcademicYearId`, `HolidayDate`, `HolidayName`, `HolidayType`, `IsActive`).
- `[Departments.sql:mst.Departments]`: Academic/administrative departments (`DepartmentId` PK, `DepartmentCode` UQ, `DepartmentName`, `IsAcademic`, `IsActive`).
- `[Programs.sql:mst.Programs]`: Degree programs (`ProgramId` PK, `DepartmentId`, `ProgramCode` UQ, `DegreeLevel`, `DurationYears`, `TotalSemesters`, `IntakeCapacity`, `IsActive`).
- `[Regulations.sql:mst.Regulations]`: Program regulations and attendance/pass thresholds (`RegulationId` PK, `ProgramId`, `RegulationCode` UQ, `MinAttendancePercent`, `CondonationMinPercent`, `PassMinTotalPercent`, `IsActive`).
- `[GradingSchemeEntries.sql:mst.GradingSchemeEntries]`: CBCS grade bands per regulation (`GradingSchemeEntryId` PK, `RegulationId`, `GradeLetter`, `GradePoint`, `MinPercent`, `MaxPercent`, `IsPassGrade`).
- `[Courses.sql:mst.Courses]`: Course catalog (`CourseId` PK, `DepartmentId`, `ProgramId`, `CourseCode` UQ, `CourseType`, `SemesterNumber`, `Credits`, `MaxInternalMarks`, `MaxExternalMarks`, `IsActive`).
- `[Sections.sql:mst.Sections]`: Class sections per program, year, and semester (`SectionId` PK, `ProgramId`, `AcademicYearId`, `SemesterNumber`, `SectionCode`, `BatchLabel`, `MaxStrength`, `IsActive`).
- `[FeeHeads.sql:mst.FeeHeads]`: Fee head catalog (`FeeHeadId` PK, `FeeHeadCode` UQ, `FeeHeadName`, `Category`, `IsRefundable`, `IsActive`).

## Invariants
- `mst.AcademicYears` enforces `LifecycleState IN ('Draft','AdmissionsOpen','AcademicActive','Closing','Archived')`, `EndDate > StartDate`, and filtered unique index `IX_mst_AcademicYears_SingleDefault` (`WHERE IsCurrentDefault = 1`) allowing at most one default academic year.
- Enforces unique business keys on `InstitutionCode`, `YearCode`, `DepartmentCode`, `ProgramCode`, `RegulationCode`, `CourseCode`, `FeeHeadCode`, `(RegulationId, GradeLetter)`, `(AcademicYearId, HolidayDate)`, `(AcademicYearId, SemesterNumber)`, and `(ProgramId, AcademicYearId, SemesterNumber, SectionCode)`.
- Enforces domain CHECK constraints on `CourseType`, `DegreeLevel`, `FeeHeads.Category`, `HolidayType`, percentage/grade-point bounds, and positive date spans.

## Side Effects
- Static DDL definitions creating 11 `[mst]` schema tables, constraints, and `IX_mst_AcademicYears_SingleDefault`; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
