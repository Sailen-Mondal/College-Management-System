-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists holidays scoped by academic year (FR-MST-04).

CREATE PROCEDURE [mst].[usp_MST_Holiday_List]
    @AcademicYearId BIGINT = NULL,
    @ActiveOnly     BIT    = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        h.[HolidayId],
        h.[AcademicYearId],
        ay.[YearCode],
        h.[HolidayDate],
        h.[HolidayName],
        h.[HolidayType],
        h.[IsActive]
    FROM [mst].[Holidays] AS h
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = h.[AcademicYearId]
    WHERE (@AcademicYearId IS NULL OR h.[AcademicYearId] = @AcademicYearId)
      AND (@ActiveOnly IS NULL OR h.[IsActive] = @ActiveOnly)
    ORDER BY h.[HolidayDate] ASC;
END;
GO
