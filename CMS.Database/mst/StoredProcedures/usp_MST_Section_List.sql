-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists academic sections and batches filtered by program, academic year, or semester (FR-MST-02).

CREATE PROCEDURE [mst].[usp_MST_Section_List]
    @ProgramId      BIGINT = NULL,
    @AcademicYearId BIGINT = NULL,
    @SemesterNumber INT    = NULL,
    @ActiveOnly     BIT    = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.[SectionId],
        s.[ProgramId],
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
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = s.[AcademicYearId]
    WHERE (@ProgramId IS NULL OR s.[ProgramId] = @ProgramId)
      AND (@AcademicYearId IS NULL OR s.[AcademicYearId] = @AcademicYearId)
      AND (@SemesterNumber IS NULL OR s.[SemesterNumber] = @SemesterNumber)
      AND (@ActiveOnly IS NULL OR s.[IsActive] = @ActiveOnly)
    ORDER BY p.[ProgramCode] ASC, s.[SemesterNumber] ASC, s.[SectionCode] ASC;
END;
GO
