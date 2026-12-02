-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Persists a rendered SMS message into the Dev/UAT In-App SMS Sandbox log.

CREATE PROCEDURE [comm].[usp_COM_SmsSandbox_Insert]
    @OutboxJobId     BIGINT         = NULL,
    @RecipientMobile NVARCHAR(32),
    @MessageText     NVARCHAR(1000),
    @JobType         NVARCHAR(64),
    @DltTemplateId   NVARCHAR(64)   = NULL,
    @CorrelationId   NVARCHAR(64)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [comm].[SmsSandboxMessages]
    (
        [OutboxJobId],
        [RecipientMobile],
        [MessageText],
        [JobType],
        [DltTemplateId],
        [CorrelationId],
        [CreatedAtUtc]
    )
    VALUES
    (
        @OutboxJobId,
        @RecipientMobile,
        @MessageText,
        @JobType,
        @DltTemplateId,
        @CorrelationId,
        SYSUTCDATETIME()
    );

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [SmsSandboxMessageId];
END;
GO
