-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Resets a Failed or DeadLetter outbox job back to Pending for manual retry.

CREATE PROCEDURE [comm].[usp_COM_OutboxJob_RetryDeadLetter]
    @OutboxJobId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [comm].[OutboxJobs]
    SET
        [Status]         = N'Pending',
        [AttemptCount]   = 0,
        [NextAttemptUtc] = SYSUTCDATETIME(),
        [LockedBy]       = NULL,
        [LockedUntilUtc] = NULL,
        [LastError]      = NULL,
        [ProcessedAtUtc] = NULL
    WHERE [OutboxJobId] = @OutboxJobId
      AND [Status] IN (N'Failed', N'DeadLetter');

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
