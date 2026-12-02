-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Updates the status of an existing timetable substitute arrangement (FR-TT-04).

CREATE PROCEDURE [tt].[usp_TT_Substitute_UpdateStatus]
    @SubstituteAssignmentId BIGINT,
    @Status                 NVARCHAR(24),
    @Remarks                NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Status NOT IN (N'Confirmed', N'Completed', N'Cancelled')
    BEGIN
        THROW 50127, N'Status must be Confirmed, Completed, or Cancelled.', 1;
    END;

    BEGIN TRAN;

    DECLARE @CurrentStatus NVARCHAR(24);
    SELECT @CurrentStatus = [Status]
    FROM [tt].[TimetableSubstitutes] WITH (UPDLOCK, HOLDLOCK)
    WHERE [SubstituteAssignmentId] = @SubstituteAssignmentId;

    IF @CurrentStatus IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50129, N'Substitute assignment was not found.', 1;
    END;

    IF @CurrentStatus = N'Cancelled'
    BEGIN
        ROLLBACK TRAN;
        THROW 50127, N'A cancelled substitute assignment cannot be modified.', 1;
    END;

    IF @CurrentStatus = N'Completed' AND @Status <> N'Completed'
    BEGIN
        ROLLBACK TRAN;
        THROW 50127, N'A completed substitute assignment cannot be transitioned.', 1;
    END;

    UPDATE [tt].[TimetableSubstitutes]
    SET
        [Status]       = @Status,
        [Remarks]      = COALESCE(@Remarks, [Remarks]),
        [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [SubstituteAssignmentId] = @SubstituteAssignmentId;

    DECLARE @Rows INT = @@ROWCOUNT;

    COMMIT TRAN;

    SELECT @Rows AS [UpdatedCount];
END;
GO
