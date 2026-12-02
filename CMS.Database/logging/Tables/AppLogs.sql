-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Structured application logs table written exclusively via cms_log_writer role (Serilog or TVP bulk insert).

CREATE TABLE [logging].[AppLogs]
(
    [Id]              BIGINT         IDENTITY(1, 1) NOT NULL,
    [Message]         NVARCHAR(MAX)  NULL,
    [MessageTemplate] NVARCHAR(MAX)  NULL,
    [Level]           NVARCHAR(128)  NOT NULL,
    [TimeStamp]       DATETIME2(3)   NOT NULL CONSTRAINT [DF_logging_AppLogs_TimeStamp] DEFAULT (SYSUTCDATETIME()),
    [Exception]       NVARCHAR(MAX)  NULL,
    [Properties]      NVARCHAR(MAX)  NULL,
    [CorrelationId]   NVARCHAR(64)   NULL,
    [UserId]          BIGINT         NULL,
    [SourceContext]   NVARCHAR(256)  NULL,
    [RequestPath]     NVARCHAR(512)  NULL,
    CONSTRAINT [PK_logging_AppLogs] PRIMARY KEY CLUSTERED ([Id] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_logging_AppLogs_TimeStamp]
    ON [logging].[AppLogs] ([TimeStamp] DESC)
    INCLUDE ([Level], [CorrelationId], [UserId]);
GO

CREATE NONCLUSTERED INDEX [IX_logging_AppLogs_CorrelationId]
    ON [logging].[AppLogs] ([CorrelationId] ASC, [TimeStamp] DESC)
    WHERE ([CorrelationId] IS NOT NULL);
GO
