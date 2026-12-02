-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Table-Valued Parameter type used by logging.usp_LOG_AppLogs_BulkInsert for batched structured log writes.

CREATE TYPE [logging].[AppLogTableType] AS TABLE
(
    [Message]         NVARCHAR(MAX) NULL,
    [MessageTemplate] NVARCHAR(MAX) NULL,
    [Level]           NVARCHAR(128) NOT NULL,
    [TimeStamp]       DATETIME2(3)  NOT NULL,
    [Exception]       NVARCHAR(MAX) NULL,
    [Properties]      NVARCHAR(MAX) NULL,
    [CorrelationId]   NVARCHAR(64)  NULL,
    [UserId]          BIGINT        NULL,
    [SourceContext]   NVARCHAR(256) NULL,
    [RequestPath]     NVARCHAR(512) NULL
);
GO
