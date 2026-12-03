-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists course-level grade breakdowns for mark sheets and grade cards (FR-EXM-07).

CREATE PROCEDURE [exam].[usp_EXM_CourseResult_List]
    @ExamCycleId BIGINT,
    @StudentId   BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [CourseResultId],
        [ExamCycleId],
        [StudentId],
        [CourseId],
        [CourseCode],
        [CourseTitle],
        [Credits],
        [TotalWeightedMarks],
        [GradeLetter],
        [GradePoint],
        [IsPass],
        [IsBacklog],
        [IsUfmHold]
    FROM [exam].[StudentCourseResults]
    WHERE [ExamCycleId] = @ExamCycleId
      AND (@StudentId IS NULL OR [StudentId] = @StudentId)
    ORDER BY [CourseCode] ASC;
END;
GO
