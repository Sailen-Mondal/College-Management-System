-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists Exam Types with weightages, max marks, and pass thresholds (FR-EXM-01).

CREATE PROCEDURE [exam].[usp_EXM_Type_List]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [ExamTypeId],
        [TypeCode],
        [TypeName],
        [WeightagePercent],
        [MaxMarks],
        [PassingPercent],
        [IsActive]
    FROM [exam].[ExamTypes]
    WHERE [IsActive] = 1
    ORDER BY [WeightagePercent] ASC, [TypeCode] ASC;
END;
GO
