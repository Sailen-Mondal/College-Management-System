-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Inserts a batch of structured log records from [logging].[AppLogTableType] into [logging].[AppLogs].

CREATE PROCEDURE [logging].[usp_LOG_AppLogs_BulkInsert]
    @Logs [logging].[AppLogTableType] READONLY
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [logging].[AppLogs]
    (
        [Message],
        [MessageTemplate],
        [Level],
        [TimeStamp],
        [Exception],
        [Properties],
        [CorrelationId],
        [UserId],
        [SourceContext],
        [RequestPath]
    )
    SELECT
        [Message],
        [MessageTemplate],
        [Level],
        [TimeStamp],
        [Exception],
        [Properties],
        [CorrelationId],
        [UserId],
        [SourceContext],
        [RequestPath]
    FROM @Logs;

    SELECT @@ROWCOUNT AS [InsertedCount];
END;
GO
