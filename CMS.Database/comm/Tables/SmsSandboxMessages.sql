-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores rendered SMS payloads for the Dev/UAT In-App SMS Sandbox prior to live TRAI DLT gateway activation.

CREATE TABLE [comm].[SmsSandboxMessages]
(
    [SmsSandboxMessageId] BIGINT         IDENTITY(1, 1) NOT NULL,
    [OutboxJobId]         BIGINT         NULL,
    [RecipientMobile]     NVARCHAR(32)   NOT NULL,
    [MessageText]         NVARCHAR(1000) NOT NULL,
    [JobType]             NVARCHAR(64)   NOT NULL,
    [DltTemplateId]       NVARCHAR(64)   NULL,
    [CorrelationId]       NVARCHAR(64)   NULL,
    [CreatedAtUtc]        DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_SmsSandboxMessages_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_SmsSandboxMessages] PRIMARY KEY CLUSTERED ([SmsSandboxMessageId] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_SmsSandboxMessages_Created]
    ON [comm].[SmsSandboxMessages] ([CreatedAtUtc] DESC, [SmsSandboxMessageId] DESC);
GO
