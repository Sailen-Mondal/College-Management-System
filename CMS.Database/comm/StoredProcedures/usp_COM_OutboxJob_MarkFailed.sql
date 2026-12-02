-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Records a failed outbox dispatch attempt, scheduling retry backoff or transitioning exhausted jobs to DeadLetter.

CREATE PROCEDURE [comm].[usp_COM_OutboxJob_MarkFailed]
    @OutboxJobId       BIGINT,
    @ErrorMessage      NVARCHAR(2000),
    @RetryDelaySeconds INT           = 60,
    @WorkerId          NVARCHAR(128) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @RetryDelaySeconds IS NULL OR @RetryDelaySeconds < 5 SET @RetryDelaySeconds = 60;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @NextAttemptUtc DATETIME2(3) = DATEADD(SECOND, @RetryDelaySeconds, @NowUtc);

    UPDATE [comm].[OutboxJobs]
    SET
        [Status]         = CASE WHEN [AttemptCount] >= [MaxAttempts] THEN N'DeadLetter' ELSE N'Pending' END,
        [NextAttemptUtc] = CASE WHEN [AttemptCount] >= [MaxAttempts] THEN [NextAttemptUtc] ELSE @NextAttemptUtc END,
        [LockedBy]       = NULL,
        [LockedUntilUtc] = NULL,
        [LastError]      = @ErrorMessage,
        [ProcessedAtUtc] = CASE WHEN [AttemptCount] >= [MaxAttempts] THEN @NowUtc ELSE [ProcessedAtUtc] END
    WHERE [OutboxJobId] = @OutboxJobId
      AND (@WorkerId IS NULL OR [LockedBy] = @WorkerId);

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
