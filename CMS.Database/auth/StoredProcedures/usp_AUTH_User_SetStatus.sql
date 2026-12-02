-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Updates active status, lockout unlock, and password-change flag for a user account (FR-AUTH-05, FR-AUTH-06).

CREATE PROCEDURE [auth].[usp_AUTH_User_SetStatus]
    @UserId             BIGINT,
    @IsActive           BIT = NULL,
    @UnlockAccount      BIT = 0,
    @MustChangePassword BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @UpdatedCount INT = 0;

    BEGIN TRAN;

    UPDATE [auth].[Users]
    SET
        [IsActive]           = COALESCE(@IsActive, [IsActive]),
        [MustChangePassword] = COALESCE(@MustChangePassword, [MustChangePassword]),
        [FailedLoginCount]   = CASE WHEN @UnlockAccount = 1 THEN 0 ELSE [FailedLoginCount] END,
        [LockoutEndUtc]      = CASE WHEN @UnlockAccount = 1 THEN NULL ELSE [LockoutEndUtc] END,
        [UpdatedAtUtc]       = @NowUtc
    WHERE [UserId] = @UserId;

    SET @UpdatedCount = @@ROWCOUNT;

    IF @UpdatedCount > 0 AND @IsActive = 0
    BEGIN
        UPDATE [auth].[UserSessions]
        SET
            [IsRevoked]         = 1,
            [RevokedAtUtc]      = @NowUtc,
            [LastActivityAtUtc] = @NowUtc
        WHERE [UserId] = @UserId
          AND [IsRevoked] = 0;
    END;

    COMMIT TRAN;

    SELECT @UpdatedCount AS [UpdatedCount];
END;
GO
