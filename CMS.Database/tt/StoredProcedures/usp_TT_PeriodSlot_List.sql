-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists academic timetable period slots ordered by shift and period number (FR-TT-01).

CREATE PROCEDURE [tt].[usp_TT_PeriodSlot_List]
    @AcademicYearId BIGINT = NULL,
    @ActiveOnly     BIT    = NULL,
    @IncludeBreaks  BIT    = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ps.[PeriodSlotId],
        ps.[AcademicYearId],
        ay.[YearCode],
        ps.[SlotCode],
        ps.[SlotName],
        ps.[ShiftName],
        ps.[PeriodNumber],
        ps.[StartTime],
        ps.[EndTime],
        ps.[IsBreak],
        ps.[WorkingDaysCsv],
        ps.[IsActive],
        ps.[CreatedAtUtc],
        ps.[UpdatedAtUtc]
    FROM [tt].[PeriodSlots] AS ps
    LEFT JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = ps.[AcademicYearId]
    WHERE (@AcademicYearId IS NULL OR ps.[AcademicYearId] IS NULL OR ps.[AcademicYearId] = @AcademicYearId)
      AND (@ActiveOnly IS NULL OR ps.[IsActive] = @ActiveOnly)
      AND (@IncludeBreaks = 1 OR ps.[IsBreak] = 0)
    ORDER BY ps.[ShiftName] ASC, ps.[PeriodNumber] ASC, ps.[StartTime] ASC;
END;
GO
