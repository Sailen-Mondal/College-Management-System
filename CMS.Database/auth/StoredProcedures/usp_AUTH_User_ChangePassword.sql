-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Updates a user's PBKDF2-SHA256 password hash/salt and optionally revokes other active sessions (FR-AUTH-04, FR-AUTH-06).

CREATE PROCEDURE [auth].[usp_AUTH_User_ChangePassword]
    @UserId              BIGINT,
    @PasswordHash        NVARCHAR(512),
    @PasswordSalt        NVARCHAR(128),
    @MustChangePassword  BIT          = 0,
    @RevokeOtherSessions BIT          = 0,
    @CurrentSessionId    NVARCHAR(64) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @UpdatedCount INT = 0;

    BEGIN TRAN;

    UPDATE [auth].[Users]
    SET
        [PasswordHash]         = @PasswordHash,
        [PasswordSalt]         = @PasswordSalt,
        [MustChangePassword]   = @MustChangePassword,
        [FailedLoginCount]     = 0,
        [LockoutEndUtc]        = NULL,
        [PasswordUpdatedAtUtc] = @NowUtc,
        [UpdatedAtUtc]         = @NowUtc
    WHERE [UserId] = @UserId;

    SET @UpdatedCount = @@ROWCOUNT;

    IF @UpdatedCount > 0 AND @RevokeOtherSessions = 1
    BEGIN
        UPDATE [auth].[UserSessions]
        SET
            [IsRevoked]         = 1,
            [RevokedAtUtc]      = @NowUtc,
            [LastActivityAtUtc] = @NowUtc
        WHERE [UserId] = @UserId
          AND [IsRevoked] = 0
          AND (@CurrentSessionId IS NULL OR [SessionId] <> @CurrentSessionId);
    END;

    COMMIT TRAN;

    SELECT @UpdatedCount AS [UpdatedCount];
END;
GO
