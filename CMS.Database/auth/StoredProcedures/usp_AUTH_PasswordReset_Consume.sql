-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Atomically verifies and consumes a password reset OTP token by UserId or UsernameOrEmail, updates credentials, and revokes active sessions (FR-AUTH-04).

CREATE PROCEDURE [auth].[usp_AUTH_PasswordReset_Consume]
    @UserId          BIGINT        = NULL,
    @UsernameOrEmail NVARCHAR(256) = NULL,
    @OtpHash         NVARCHAR(256),
    @NewPasswordHash NVARCHAR(512),
    @NewPasswordSalt NVARCHAR(128)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @TargetUserId BIGINT = @UserId;
    DECLARE @TokenId BIGINT = NULL;
    DECLARE @IsConsumed BIT = 0;
    DECLARE @Status NVARCHAR(32) = N'InvalidOrExpiredToken';

    IF @TargetUserId IS NULL AND @UsernameOrEmail IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @TargetUserId = [UserId]
        FROM [auth].[Users]
        WHERE ([Username] = @UsernameOrEmail OR [Email] = @UsernameOrEmail)
          AND [IsActive] = 1;
    END;

    BEGIN TRAN;

    IF @TargetUserId IS NOT NULL
    BEGIN
        SELECT TOP (1)
            @TokenId = [TokenId]
        FROM [auth].[PasswordResetTokens] WITH (UPDLOCK, HOLDLOCK)
        WHERE [UserId] = @TargetUserId
          AND [OtpHash] = @OtpHash
          AND [ConsumedAtUtc] IS NULL
          AND [ExpiresAtUtc] >= @NowUtc
        ORDER BY [CreatedAtUtc] DESC, [TokenId] DESC;

        IF @TokenId IS NOT NULL
        BEGIN
            UPDATE [auth].[PasswordResetTokens]
            SET [ConsumedAtUtc] = @NowUtc
            WHERE [TokenId] = @TokenId;

            UPDATE [auth].[Users]
            SET
                [PasswordHash]         = @NewPasswordHash,
                [PasswordSalt]         = @NewPasswordSalt,
                [MustChangePassword]   = 0,
                [FailedLoginCount]     = 0,
                [LockoutEndUtc]        = NULL,
                [PasswordUpdatedAtUtc] = @NowUtc,
                [UpdatedAtUtc]         = @NowUtc
            WHERE [UserId] = @TargetUserId;

            UPDATE [auth].[UserSessions]
            SET
                [IsRevoked]         = 1,
                [RevokedAtUtc]      = @NowUtc,
                [LastActivityAtUtc] = @NowUtc
            WHERE [UserId] = @TargetUserId
              AND [IsRevoked] = 0;

            SET @IsConsumed = 1;
            SET @Status = N'PasswordResetSuccess';
        END;
    END;

    COMMIT TRAN;

    SELECT
        @IsConsumed   AS [IsConsumed],
        @TokenId      AS [TokenId],
        ISNULL(@TargetUserId, 0) AS [UserId],
        @Status       AS [Status];
END;
GO
