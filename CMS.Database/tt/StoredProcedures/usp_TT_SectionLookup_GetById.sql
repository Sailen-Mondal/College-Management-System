-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Retrieves section metadata including owning department and program for timetable ownership and header rendering.

CREATE PROCEDURE [tt].[usp_TT_SectionLookup_GetById]
    @SectionId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        s.[SectionId],
        s.[ProgramId],
        p.[DepartmentId],
        d.[DepartmentCode],
        p.[ProgramCode],
        p.[ProgramName],
        s.[AcademicYearId],
        ay.[YearCode],
        s.[SemesterNumber],
        s.[SectionCode],
        s.[BatchLabel],
        s.[MaxStrength],
        s.[IsActive]
    FROM [mst].[Sections] AS s
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = s.[ProgramId]
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = p.[DepartmentId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = s.[AcademicYearId]
    WHERE s.[SectionId] = @SectionId;
END;
GO
