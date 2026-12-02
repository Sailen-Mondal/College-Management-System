-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Stores hashed two-factor authentication OTP challenges with attempt tracking (FR-AUTH-07).

CREATE TABLE [auth].[TwoFactorChallenges]
(
    [ChallengeId]   NVARCHAR(64)  NOT NULL,
    [UserId]        BIGINT        NOT NULL,
    [OtpHash]       NVARCHAR(256) NOT NULL,
    [Purpose]       NVARCHAR(32)  NOT NULL,
    [ExpiresAtUtc]  DATETIME2(3)  NOT NULL,
    [VerifiedAtUtc] DATETIME2(3)  NULL,
    [AttemptCount]  INT           NOT NULL CONSTRAINT [DF_auth_TwoFactorChallenges_AttemptCount] DEFAULT (0),
    [CreatedAtUtc]  DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_TwoFactorChallenges_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_auth_TwoFactorChallenges] PRIMARY KEY CLUSTERED ([ChallengeId] ASC),
    CONSTRAINT [FK_auth_TwoFactorChallenges_Users] FOREIGN KEY ([UserId])
        REFERENCES [auth].[Users] ([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_TwoFactorChallenges_User]
    ON [auth].[TwoFactorChallenges] ([UserId] ASC, [ExpiresAtUtc] DESC);
GO
