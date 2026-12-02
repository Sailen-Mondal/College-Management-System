-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists semesters for a specific academic year (FR-MST-01).

CREATE PROCEDURE [mst].[usp_MST_Semester_ListByYear]
    @AcademicYearId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [SemesterId],
        [AcademicYearId],
        [SemesterNumber],
        [SemesterName],
        [StartDate],
        [EndDate],
        [IsActive]
    FROM [mst].[Semesters]
    WHERE [AcademicYearId] = @AcademicYearId
    ORDER BY [SemesterNumber] ASC;
END;
GO
