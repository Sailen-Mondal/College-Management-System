-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Marks a claimed outbox job as Completed and clears worker lock metadata.

CREATE PROCEDURE [comm].[usp_COM_OutboxJob_MarkComplete]
    @OutboxJobId BIGINT,
    @WorkerId    NVARCHAR(128) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [comm].[OutboxJobs]
    SET
        [Status]         = N'Completed',
        [LockedBy]       = NULL,
        [LockedUntilUtc] = NULL,
        [LastError]      = NULL,
        [ProcessedAtUtc] = SYSUTCDATETIME()
    WHERE [OutboxJobId] = @OutboxJobId
      AND (@WorkerId IS NULL OR [LockedBy] = @WorkerId);

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
