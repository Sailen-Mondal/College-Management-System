-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Transactional outbox queue table polled by CMS.Worker for async Email, SMS, receipt PDF, and alert dispatch.

CREATE TABLE [comm].[OutboxJobs]
(
    [OutboxJobId]    BIGINT         IDENTITY(1, 1) NOT NULL,
    [JobType]        NVARCHAR(64)   NOT NULL,
    [Channel]        NVARCHAR(32)   NOT NULL,
    [Recipient]      NVARCHAR(256)  NOT NULL,
    [Subject]        NVARCHAR(256)  NULL,
    [PayloadJson]    NVARCHAR(MAX)  NOT NULL,
    [Status]         NVARCHAR(24)   NOT NULL CONSTRAINT [DF_comm_OutboxJobs_Status] DEFAULT (N'Pending'),
    [AttemptCount]   INT            NOT NULL CONSTRAINT [DF_comm_OutboxJobs_AttemptCount] DEFAULT (0),
    [MaxAttempts]    INT            NOT NULL CONSTRAINT [DF_comm_OutboxJobs_MaxAttempts] DEFAULT (5),
    [NextAttemptUtc] DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_OutboxJobs_NextAttemptUtc] DEFAULT (SYSUTCDATETIME()),
    [LockedBy]       NVARCHAR(128)  NULL,
    [LockedUntilUtc] DATETIME2(3)   NULL,
    [LastError]      NVARCHAR(2000) NULL,
    [CorrelationId]  NVARCHAR(64)   NULL,
    [CreatedAtUtc]   DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_OutboxJobs_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [ProcessedAtUtc] DATETIME2(3)   NULL,
    CONSTRAINT [PK_comm_OutboxJobs] PRIMARY KEY CLUSTERED ([OutboxJobId] ASC),
    CONSTRAINT [CK_comm_OutboxJobs_Status] CHECK ([Status] IN (N'Pending', N'Processing', N'Completed', N'Failed', N'DeadLetter'))
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_OutboxJobs_PendingClaim]
    ON [comm].[OutboxJobs] ([NextAttemptUtc] ASC, [OutboxJobId] ASC)
    INCLUDE ([JobType], [Channel], [Status], [AttemptCount], [MaxAttempts], [LockedUntilUtc])
    WHERE ([Status] IN (N'Pending', N'Processing'));
GO
