-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists recent In-App SMS Sandbox messages for Dev/UAT verification without live DLT charges.

CREATE PROCEDURE [comm].[usp_COM_SmsSandbox_List]
    @RecipientMobile NVARCHAR(32) = NULL,
    @JobType         NVARCHAR(64) = NULL,
    @MaxRows         INT          = 50
AS
BEGIN
    SET NOCOUNT ON;

    IF @MaxRows IS NULL OR @MaxRows < 1 SET @MaxRows = 50;
    IF @MaxRows > 200 SET @MaxRows = 200;

    SELECT TOP (@MaxRows)
        [SmsSandboxMessageId],
        [OutboxJobId],
        [RecipientMobile],
        [MessageText],
        [JobType],
        [DltTemplateId],
        [CorrelationId],
        [CreatedAtUtc]
    FROM [comm].[SmsSandboxMessages]
    WHERE (@RecipientMobile IS NULL OR [RecipientMobile] LIKE N'%' + @RecipientMobile + N'%')
      AND (@JobType IS NULL OR [JobType] = @JobType)
    ORDER BY [SmsSandboxMessageId] DESC;
END;
GO
