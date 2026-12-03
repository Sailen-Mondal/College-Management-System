-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Publishes all semester results for an Exam Cycle cleanly (FR-EXM-07).

CREATE PROCEDURE [exam].[usp_EXM_Cycle_Publish]
    @ExamCycleId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    BEGIN TRAN;

    UPDATE [exam].[ExamCycles]
    SET [ResultsPublished] = 1, [PublishedAtUtc] = @NowUtc
    WHERE [ExamCycleId] = @ExamCycleId;

    UPDATE [exam].[StudentSemesterResults]
    SET [IsPublished] = 1, [PublishedAtUtc] = @NowUtc
    WHERE [ExamCycleId] = @ExamCycleId;

    DECLARE @Count INT = @@ROWCOUNT;

    COMMIT TRAN;

    SELECT @Count AS [PublishedCount];
END;
GO
