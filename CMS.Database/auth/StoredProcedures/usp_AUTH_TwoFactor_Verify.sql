-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Atomically verifies a two-factor OTP challenge enforcing expiry, single-use, and max-attempt throttling (FR-AUTH-07).

CREATE PROCEDURE [auth].[usp_AUTH_TwoFactor_Verify]
    @ChallengeId NVARCHAR(64),
    @OtpHash     NVARCHAR(256),
    @MaxAttempts INT = 5
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MaxAttempts IS NULL OR @MaxAttempts < 1 SET @MaxAttempts = 5;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @IsVerified BIT = 0;
    DECLARE @VerificationStatus NVARCHAR(32) = N'NotFound';
    DECLARE @UserId BIGINT = NULL;
    DECLARE @ExpectedHash NVARCHAR(256) = NULL;
    DECLARE @Purpose NVARCHAR(32) = NULL;
    DECLARE @ExpiresAtUtc DATETIME2(3) = NULL;
    DECLARE @VerifiedAtUtc DATETIME2(3) = NULL;
    DECLARE @AttemptCount INT = 0;

    BEGIN TRAN;

    SELECT
        @UserId        = [UserId],
        @ExpectedHash  = [OtpHash],
        @Purpose       = [Purpose],
        @ExpiresAtUtc  = [ExpiresAtUtc],
        @VerifiedAtUtc = [VerifiedAtUtc],
        @AttemptCount  = [AttemptCount]
    FROM [auth].[TwoFactorChallenges] WITH (UPDLOCK, HOLDLOCK)
    WHERE [ChallengeId] = @ChallengeId;

    IF @UserId IS NULL
    BEGIN
        SET @VerificationStatus = N'NotFound';
    END
    ELSE IF @VerifiedAtUtc IS NOT NULL
    BEGIN
        SET @VerificationStatus = N'AlreadyUsed';
    END
    ELSE IF @ExpiresAtUtc < @NowUtc
    BEGIN
        SET @VerificationStatus = N'Expired';
    END
    ELSE IF @AttemptCount >= @MaxAttempts
    BEGIN
        SET @VerificationStatus = N'MaxAttemptsExceeded';
    END
    ELSE IF @ExpectedHash = @OtpHash
    BEGIN
        SET @AttemptCount = @AttemptCount + 1;

        UPDATE [auth].[TwoFactorChallenges]
        SET
            [VerifiedAtUtc] = @NowUtc,
            [AttemptCount]  = @AttemptCount
        WHERE [ChallengeId] = @ChallengeId;

        SET @IsVerified = 1;
        SET @VerificationStatus = N'Verified';
    END
    ELSE
    BEGIN
        SET @AttemptCount = @AttemptCount + 1;

        UPDATE [auth].[TwoFactorChallenges]
        SET [AttemptCount] = @AttemptCount
        WHERE [ChallengeId] = @ChallengeId;

        SET @IsVerified = 0;
        SET @VerificationStatus = CASE
            WHEN @AttemptCount >= @MaxAttempts THEN N'MaxAttemptsExceeded'
            ELSE N'InvalidCode'
        END;
    END;

    COMMIT TRAN;

    SELECT
        @IsVerified         AS [IsVerified],
        @VerificationStatus AS [VerificationStatus],
        @ChallengeId        AS [ChallengeId],
        @UserId             AS [UserId],
        @Purpose            AS [Purpose],
        @AttemptCount       AS [AttemptCount];
END;
GO
