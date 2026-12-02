-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists faculty subject allocations per section, semester, department, and academic year (FR-FAC-02).

CREATE PROCEDURE [fac].[usp_FAC_SubjectAllocation_List]
    @FacultyId      BIGINT = NULL,
    @DepartmentId   BIGINT = NULL,
    @AcademicYearId BIGINT = NULL,
    @SemesterNumber INT    = NULL,
    @SectionId      BIGINT = NULL,
    @ActiveOnly     BIT    = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        sa.[SubjectAllocationId],
        sa.[FacultyId],
        f.[EmployeeCode],
        f.[FullName] AS [FacultyName],
        f.[Designation],
        f.[DepartmentId],
        d.[DepartmentCode],
        sa.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        c.[CourseType],
        c.[Credits],
        sa.[SectionId],
        s.[SectionCode],
        p.[ProgramCode],
        sa.[AcademicYearId],
        ay.[YearCode],
        sa.[SemesterId],
        sa.[SemesterNumber],
        sa.[RoleType],
        sa.[WeeklyHours],
        sa.[AllocatedByUserId],
        sa.[Remarks],
        sa.[IsActive],
        sa.[CreatedAtUtc],
        sa.[UpdatedAtUtc]
    FROM [fac].[SubjectAllocations] AS sa
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = sa.[FacultyId]
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = sa.[CourseId]
    INNER JOIN [mst].[Sections] AS s ON s.[SectionId] = sa.[SectionId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = s.[ProgramId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = sa.[AcademicYearId]
    WHERE (@FacultyId IS NULL OR sa.[FacultyId] = @FacultyId)
      AND (@DepartmentId IS NULL OR f.[DepartmentId] = @DepartmentId)
      AND (@AcademicYearId IS NULL OR sa.[AcademicYearId] = @AcademicYearId)
      AND (@SemesterNumber IS NULL OR sa.[SemesterNumber] = @SemesterNumber)
      AND (@SectionId IS NULL OR sa.[SectionId] = @SectionId)
      AND (@ActiveOnly IS NULL OR sa.[IsActive] = @ActiveOnly)
    ORDER BY ay.[YearCode] DESC, sa.[SemesterNumber] ASC, p.[ProgramCode] ASC, s.[SectionCode] ASC, c.[CourseCode] ASC;
END;
GO
