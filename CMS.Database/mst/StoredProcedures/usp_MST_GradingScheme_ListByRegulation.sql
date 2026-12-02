-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists grading scheme entries ordered by descending grade points for a regulation (FR-MST-03).

CREATE PROCEDURE [mst].[usp_MST_GradingScheme_ListByRegulation]
    @RegulationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [GradingSchemeEntryId],
        [RegulationId],
        [GradeLetter],
        [GradePoint],
        [MinPercent],
        [MaxPercent],
        [IsPassGrade],
        [Description]
    FROM [mst].[GradingSchemeEntries]
    WHERE [RegulationId] = @RegulationId
    ORDER BY [MaxPercent] DESC, [GradePoint] DESC;
END;
GO
