-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Revokes a single user session by SessionId with optional UserId ownership check (FR-AUTH-02, FR-AUTH-08).

CREATE PROCEDURE [auth].[usp_AUTH_Session_Revoke]
    @SessionId NVARCHAR(64),
    @UserId    BIGINT = NULL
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
    WHERE [SessionId] = @SessionId
      AND [IsRevoked] = 0
      AND (@UserId IS NULL OR [UserId] = @UserId);

    SELECT @@ROWCOUNT AS [RevokedCount];
END;
GO
