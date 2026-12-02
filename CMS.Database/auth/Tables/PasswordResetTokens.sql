-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Stores hashed single-use password reset OTPs with expiration and consumption timestamps (FR-AUTH-04).

CREATE TABLE [auth].[PasswordResetTokens]
(
    [TokenId]       BIGINT        IDENTITY(1, 1) NOT NULL,
    [UserId]        BIGINT        NOT NULL,
    [OtpHash]       NVARCHAR(256) NOT NULL,
    [ExpiresAtUtc]  DATETIME2(3)  NOT NULL,
    [ConsumedAtUtc] DATETIME2(3)  NULL,
    [CreatedAtUtc]  DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_PasswordResetTokens_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_auth_PasswordResetTokens] PRIMARY KEY CLUSTERED ([TokenId] ASC),
    CONSTRAINT [FK_auth_PasswordResetTokens_Users] FOREIGN KEY ([UserId])
        REFERENCES [auth].[Users] ([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_PasswordResetTokens_UserActive]
    ON [auth].[PasswordResetTokens] ([UserId] ASC, [ExpiresAtUtc] DESC)
    WHERE ([ConsumedAtUtc] IS NULL);
GO
