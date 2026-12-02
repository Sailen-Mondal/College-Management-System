-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Revokes all active sessions for a user across devices with optional current-session exclusion (FR-AUTH-08).

CREATE PROCEDURE [auth].[usp_AUTH_Session_RevokeAllByUser]
    @UserId           BIGINT,
    @ExcludeSessionId NVARCHAR(64) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    UPDATE [auth].[UserSessions]
    SET
        [IsRevoked]         = 1,
        [RevokedAtUtc]      = @NowUtc,
        [LastActivityAtUtc] = @NowUtc
    WHERE [UserId] = @UserId
      AND [IsRevoked] = 0
      AND (@ExcludeSessionId IS NULL OR [SessionId] <> @ExcludeSessionId);

    SELECT @@ROWCOUNT AS [RevokedCount];
END;
GO
