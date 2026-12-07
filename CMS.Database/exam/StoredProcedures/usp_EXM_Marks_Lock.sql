-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Locks submitted assessment marks for a course and exam type preventing unmoderated edits (FR-EXM-04).

CREATE PROCEDURE [exam].[usp_EXM_Marks_Lock]
    @ExamCycleId BIGINT,
    @ExamTypeId  BIGINT,
    @CourseId    BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE [exam].[ExamMarks]
    SET [IsLocked] = 1, [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [ExamCycleId] = @ExamCycleId AND [ExamTypeId] = @ExamTypeId AND [CourseId] = @CourseId;

    SELECT @@ROWCOUNT AS [LockedCount];
END;
GO
