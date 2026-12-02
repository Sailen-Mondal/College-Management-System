-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists academic years optionally filtered by CR #2 lifecycle state (FR-MST-01).

CREATE PROCEDURE [mst].[usp_MST_AcademicYear_List]
    @LifecycleState NVARCHAR(32) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [AcademicYearId],
        [YearCode],
        [YearName],
        [StartDate],
        [EndDate],
        [LifecycleState],
        [IsCurrentDefault],
        [CreatedAtUtc],
        [UpdatedAtUtc]
    FROM [mst].[AcademicYears]
    WHERE (@LifecycleState IS NULL OR [LifecycleState] = @LifecycleState)
    ORDER BY [IsCurrentDefault] DESC, [StartDate] DESC;
END;
GO
