-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Records successful and failed authentication attempts for security auditing and login history (FR-AUTH-08).

CREATE TABLE [auth].[LoginHistory]
(
    [LoginHistoryId]    BIGINT        IDENTITY(1, 1) NOT NULL,
    [UserId]            BIGINT        NULL,
    [UsernameAttempted] NVARCHAR(150) NOT NULL,
    [IsSuccess]         BIT           NOT NULL,
    [FailureReason]     NVARCHAR(200) NULL,
    [IpAddress]         NVARCHAR(45)  NULL,
    [UserAgent]         NVARCHAR(256) NULL,
    [OccurredAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_LoginHistory_OccurredAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_auth_LoginHistory] PRIMARY KEY CLUSTERED ([LoginHistoryId] ASC),
    CONSTRAINT [FK_auth_LoginHistory_Users] FOREIGN KEY ([UserId])
        REFERENCES [auth].[Users] ([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_LoginHistory_OccurredAtUtc]
    ON [auth].[LoginHistory] ([OccurredAtUtc] DESC, [LoginHistoryId] DESC);
GO

CREATE NONCLUSTERED INDEX [IX_auth_LoginHistory_User]
    ON [auth].[LoginHistory] ([UserId] ASC, [OccurredAtUtc] DESC)
    WHERE ([UserId] IS NOT NULL);
GO
