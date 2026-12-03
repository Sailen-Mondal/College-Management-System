-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores per-user in-app notification bell alerts materialized directly or via INAPP outbox jobs (FR-COM-02).

CREATE TABLE [comm].[InAppNotifications]
(
    [InAppNotificationId] BIGINT         IDENTITY(1, 1) NOT NULL,
    [UserId]              BIGINT         NOT NULL,
    [OutboxJobId]         BIGINT         NULL,
    [Title]               NVARCHAR(200)  NOT NULL,
    [Message]             NVARCHAR(1000) NOT NULL,
    [Category]            NVARCHAR(40)   NOT NULL CONSTRAINT [DF_comm_InAppNotifications_Category] DEFAULT (N'System'),
    [LinkUrl]             NVARCHAR(300)  NULL,
    [IsRead]              BIT            NOT NULL CONSTRAINT [DF_comm_InAppNotifications_IsRead] DEFAULT (0),
    [ReadAtUtc]           DATETIME2(3)   NULL,
    [CorrelationId]       NVARCHAR(64)   NULL,
    [CreatedAtUtc]        DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_InAppNotifications_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_InAppNotifications] PRIMARY KEY CLUSTERED ([InAppNotificationId] ASC),
    CONSTRAINT [FK_comm_InAppNotifications_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_InAppNotifications_UserRead]
    ON [comm].[InAppNotifications] ([UserId] ASC, [IsRead] ASC, [CreatedAtUtc] DESC, [InAppNotificationId] DESC);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_comm_InAppNotifications_OutboxUser]
    ON [comm].[InAppNotifications] ([OutboxJobId] ASC, [UserId] ASC)
    WHERE ([OutboxJobId] IS NOT NULL);
GO
