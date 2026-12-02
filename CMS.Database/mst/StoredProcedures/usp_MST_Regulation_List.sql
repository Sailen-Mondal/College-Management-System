-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists program regulations with pass and attendance criteria (FR-MST-03).

CREATE PROCEDURE [mst].[usp_MST_Regulation_List]
    @ProgramId  BIGINT = NULL,
    @ActiveOnly BIT    = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.[RegulationId],
        r.[ProgramId],
        p.[ProgramCode],
        p.[ProgramName],
        r.[RegulationCode],
        r.[RegulationName],
        r.[EffectiveFromYear],
        r.[MinAttendancePercent],
        r.[CondonationMinPercent],
        r.[PassMinTotalPercent],
        r.[IsActive]
    FROM [mst].[Regulations] AS r
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = r.[ProgramId]
    WHERE (@ProgramId IS NULL OR r.[ProgramId] = @ProgramId)
      AND (@ActiveOnly IS NULL OR r.[IsActive] = @ActiveOnly)
    ORDER BY r.[EffectiveFromYear] DESC, r.[RegulationCode] ASC;
END;
GO
