-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists active Fee Structures by academic year and program (FR-FEE-01).

CREATE PROCEDURE [fee].[usp_FEE_Structure_List]
    @AcademicYearId BIGINT = NULL,
    @ProgramId      BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        fs.[StructureId],
        fs.[AcademicYearId],
        ay.[YearCode],
        fs.[ProgramId],
        p.[ProgramCode],
        fs.[SemesterNumber],
        fs.[FeeCategory],
        fs.[FeeHeadCode],
        fs.[FeeHeadName],
        fs.[AmountInr],
        fs.[InstallmentsAllowed],
        fs.[DueDate],
        fs.[LateFinePerDayInr],
        fs.[IsActive]
    FROM [fee].[FeeStructures] AS fs
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = fs.[AcademicYearId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = fs.[ProgramId]
    WHERE (@AcademicYearId IS NULL OR fs.[AcademicYearId] = @AcademicYearId)
      AND (@ProgramId IS NULL OR fs.[ProgramId] = @ProgramId)
      AND fs.[IsActive] = 1
    ORDER BY p.[ProgramCode] ASC, fs.[SemesterNumber] ASC, fs.[FeeHeadCode] ASC;
END;
GO
