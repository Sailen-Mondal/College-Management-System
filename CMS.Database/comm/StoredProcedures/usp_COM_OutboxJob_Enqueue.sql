-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Enqueues a new notification or async background job into comm.OutboxJobs (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_OutboxJob_Enqueue]
    @JobType        NVARCHAR(64),
    @Channel        NVARCHAR(32),
    @Recipient      NVARCHAR(256),
    @Subject        NVARCHAR(256) = NULL,
    @PayloadJson    NVARCHAR(MAX),
    @MaxAttempts    INT           = 5,
    @NextAttemptUtc DATETIME2(3)  = NULL,
    @CorrelationId  NVARCHAR(64)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MaxAttempts IS NULL OR @MaxAttempts < 1 SET @MaxAttempts = 5;
    IF @MaxAttempts > 20 SET @MaxAttempts = 20;

    DECLARE @EffectiveNextUtc DATETIME2(3) = COALESCE(@NextAttemptUtc, SYSUTCDATETIME());

    INSERT INTO [comm].[OutboxJobs]
    (
        [JobType],
        [Channel],
        [Recipient],
        [Subject],
        [PayloadJson],
        [Status],
        [AttemptCount],
        [MaxAttempts],
        [NextAttemptUtc],
        [CorrelationId],
        [CreatedAtUtc]
    )
    VALUES
    (
        @JobType,
        @Channel,
        @Recipient,
        @Subject,
        @PayloadJson,
        N'Pending',
        0,
        @MaxAttempts,
        @EffectiveNextUtc,
        @CorrelationId,
        SYSUTCDATETIME()
    );

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [OutboxJobId];
END;
GO
