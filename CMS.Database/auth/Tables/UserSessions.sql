-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Tracks active refresh-token sessions with 15-second rotation grace window and device revocation (FR-AUTH-02, FR-AUTH-08).

CREATE TABLE [auth].[UserSessions]
(
    [SessionId]                  NVARCHAR(64)  NOT NULL,
    [UserId]                     BIGINT        NOT NULL,
    [RefreshTokenHash]           NVARCHAR(256) NOT NULL,
    [PreviousRefreshTokenHash]   NVARCHAR(256) NULL,
    [PreviousTokenGraceUntilUtc] DATETIME2(3)  NULL,
    [AccessTokenExpiresAtUtc]    DATETIME2(3)  NOT NULL,
    [RefreshTokenExpiresAtUtc]   DATETIME2(3)  NOT NULL,
    [DeviceInfo]                 NVARCHAR(256) NULL,
    [IpAddress]                  NVARCHAR(45)  NULL,
    [IsRevoked]                  BIT           NOT NULL CONSTRAINT [DF_auth_UserSessions_IsRevoked] DEFAULT (0),
    [RevokedAtUtc]               DATETIME2(3)  NULL,
    [CreatedAtUtc]               DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_UserSessions_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [LastActivityAtUtc]          DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_UserSessions_LastActivityAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_auth_UserSessions] PRIMARY KEY CLUSTERED ([SessionId] ASC),
    CONSTRAINT [FK_auth_UserSessions_Users] FOREIGN KEY ([UserId])
        REFERENCES [auth].[Users] ([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_UserSessions_UserActive]
    ON [auth].[UserSessions] ([UserId] ASC, [IsRevoked] ASC, [RefreshTokenExpiresAtUtc] DESC);
GO
