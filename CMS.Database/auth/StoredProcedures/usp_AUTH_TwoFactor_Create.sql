-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Creates a short-lived two-factor OTP challenge record for privileged role login verification (FR-AUTH-07).

CREATE PROCEDURE [auth].[usp_AUTH_TwoFactor_Create]
    @ChallengeId  NVARCHAR(64),
    @UserId       BIGINT,
    @OtpHash      NVARCHAR(256),
    @Purpose      NVARCHAR(32) = N'LOGIN',
    @ExpiresAtUtc DATETIME2(3)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    INSERT INTO [auth].[TwoFactorChallenges]
    (
        [ChallengeId],
        [UserId],
        [OtpHash],
        [Purpose],
        [ExpiresAtUtc],
        [VerifiedAtUtc],
        [AttemptCount],
        [CreatedAtUtc]
    )
    VALUES
    (
        @ChallengeId,
        @UserId,
        @OtpHash,
        @Purpose,
        @ExpiresAtUtc,
        NULL,
        0,
        @NowUtc
    );

    SELECT
        @ChallengeId  AS [ChallengeId],
        @UserId       AS [UserId],
        @Purpose      AS [Purpose],
        @ExpiresAtUtc AS [ExpiresAtUtc],
        @NowUtc       AS [CreatedAtUtc];
END;
GO
