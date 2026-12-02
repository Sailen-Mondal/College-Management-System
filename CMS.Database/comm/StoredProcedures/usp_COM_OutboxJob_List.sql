-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists recent outbox jobs filtered by status, channel, or job type for operational monitoring.

CREATE PROCEDURE [comm].[usp_COM_OutboxJob_List]
    @Status  NVARCHAR(24) = NULL,
    @Channel NVARCHAR(32) = NULL,
    @JobType NVARCHAR(64) = NULL,
    @MaxRows INT          = 100
AS
BEGIN
    SET NOCOUNT ON;

    IF @MaxRows IS NULL OR @MaxRows < 1 SET @MaxRows = 100;
    IF @MaxRows > 500 SET @MaxRows = 500;

    SELECT TOP (@MaxRows)
        [OutboxJobId],
        [JobType],
        [Channel],
        [Recipient],
        [Subject],
        [PayloadJson],
        [Status],
        [AttemptCount],
        [MaxAttempts],
        [NextAttemptUtc],
        [LastError],
        [CorrelationId],
        [CreatedAtUtc],
        [ProcessedAtUtc]
    FROM [comm].[OutboxJobs]
    WHERE (@Status IS NULL OR [Status] = @Status)
      AND (@Channel IS NULL OR [Channel] = @Channel)
      AND (@JobType IS NULL OR [JobType] = @JobType)
    ORDER BY [OutboxJobId] DESC;
END;
GO
