-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Moderates or revaluates locked marks with immutable MarkModerations audit trail (FR-EXM-05).

CREATE PROCEDURE [exam].[usp_EXM_Marks_Moderate]
    @MarkId           BIGINT,
    @RevisedMarks     DECIMAL(6, 2),
    @ModerationType   NVARCHAR(24),
    @Reason           NVARCHAR(300),
    @ApprovedByUserId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Previous DECIMAL(6, 2);
    DECLARE @MaxMarks DECIMAL(6, 2);

    BEGIN TRAN;

    SELECT TOP (1)
        @Previous = [MarksObtained],
        @MaxMarks = [MaxMarks]
    FROM [exam].[ExamMarks] WITH (UPDLOCK, HOLDLOCK)
    WHERE [MarkId] = @MarkId;

    IF @Previous IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    IF @RevisedMarks < 0 OR @RevisedMarks > @MaxMarks
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [RowsAffected];
        RETURN;
    END

    INSERT INTO [exam].[MarkModerations] ([MarkId], [PreviousMarks], [RevisedMarks], [ModerationType], [Reason], [ApprovedByUserId])
    VALUES (@MarkId, @Previous, @RevisedMarks, @ModerationType, @Reason, @ApprovedByUserId);

    UPDATE [exam].[ExamMarks]
    SET [MarksObtained] = @RevisedMarks, [IsAbsent] = 0, [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [MarkId] = @MarkId;

    COMMIT TRAN;

    SELECT 1 AS [RowsAffected];
END;
GO
