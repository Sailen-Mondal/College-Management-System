-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists and creates/updates Exam Types and Exam Cycles (FR-EXM-01).

CREATE PROCEDURE [exam].[usp_EXM_Cycle_And_Type_List]
    @AcademicYearId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ec.[ExamCycleId],
        ec.[CycleCode],
        ec.[CycleName],
        ec.[AcademicYearId],
        ay.[YearCode],
        ec.[SemesterNumber],
        ec.[RegulationId],
        r.[RegulationCode],
        ec.[StartDate],
        ec.[EndDate],
        ec.[ResultsPublished],
        ec.[PublishedAtUtc],
        ec.[IsActive]
    FROM [exam].[ExamCycles] AS ec
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = ec.[AcademicYearId]
    INNER JOIN [mst].[Regulations] AS r ON r.[RegulationId] = ec.[RegulationId]
    WHERE (@AcademicYearId IS NULL OR ec.[AcademicYearId] = @AcademicYearId)
    ORDER BY ec.[StartDate] DESC, ec.[CycleCode] ASC;
END;
GO
