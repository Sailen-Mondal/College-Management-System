-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Atomically claims a batch of due outbox jobs using UPDLOCK, READPAST, ROWLOCK for safe concurrent workers.

CREATE PROCEDURE [comm].[usp_COM_OutboxJob_ClaimBatch]
    @BatchSize           INT           = 20,
    @WorkerId            NVARCHAR(128) = N'cms-worker-default',
    @LockDurationSeconds INT           = 120
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @BatchSize IS NULL OR @BatchSize < 1 SET @BatchSize = 1;
    IF @BatchSize > 200 SET @BatchSize = 200;
    IF @LockDurationSeconds IS NULL OR @LockDurationSeconds < 10 SET @LockDurationSeconds = 120;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @LockUntilUtc DATETIME2(3) = DATEADD(SECOND, @LockDurationSeconds, @NowUtc);

    ;WITH [CandidateJobs] AS
    (
        SELECT TOP (@BatchSize)
            [OutboxJobId],
            [JobType],
            [Channel],
            [Recipient],
            [Subject],
            [PayloadJson],
            [Status],
            [AttemptCount],
            [MaxAttempts],
            [LockedBy],
            [LockedUntilUtc],
            [CorrelationId],
            [CreatedAtUtc]
        FROM [comm].[OutboxJobs] WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE [AttemptCount] < [MaxAttempts]
          AND
          (
              (
                  [Status] = N'Pending'
                  AND [NextAttemptUtc] <= @NowUtc
              )
              OR
              (
                  [Status] = N'Processing'
                  AND [LockedUntilUtc] IS NOT NULL
                  AND [LockedUntilUtc] < @NowUtc
              )
          )
        ORDER BY [NextAttemptUtc] ASC, [OutboxJobId] ASC
    )
    UPDATE [CandidateJobs]
    SET
        [Status]         = N'Processing',
        [AttemptCount]   = [AttemptCount] + 1,
        [LockedBy]       = @WorkerId,
        [LockedUntilUtc] = @LockUntilUtc
    OUTPUT
        [inserted].[OutboxJobId],
        [inserted].[JobType],
        [inserted].[Channel],
        [inserted].[Recipient],
        [inserted].[Subject],
        [inserted].[PayloadJson],
        [inserted].[Status],
        [inserted].[AttemptCount],
        [inserted].[MaxAttempts],
        [inserted].[CorrelationId],
        [inserted].[CreatedAtUtc];
END;
GO
