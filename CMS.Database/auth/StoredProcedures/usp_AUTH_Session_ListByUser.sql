-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Lists active or historical device sessions for a user account (FR-AUTH-08).

CREATE PROCEDURE [auth].[usp_AUTH_Session_ListByUser]
    @UserId     BIGINT,
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    SELECT
        [SessionId],
        [UserId],
        [AccessTokenExpiresAtUtc],
        [RefreshTokenExpiresAtUtc],
        [DeviceInfo],
        [IpAddress],
        [IsRevoked],
        [RevokedAtUtc],
        [CreatedAtUtc],
        [LastActivityAtUtc]
    FROM [auth].[UserSessions]
    WHERE [UserId] = @UserId
      AND (
            @ActiveOnly = 0
            OR ([IsRevoked] = 0 AND [RefreshTokenExpiresAtUtc] > @NowUtc)
          )
    ORDER BY [LastActivityAtUtc] DESC, [CreatedAtUtc] DESC;
END;
GO
