-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Creates an authenticated refresh-token session row in auth.UserSessions (FR-AUTH-02, FR-AUTH-08).

CREATE PROCEDURE [auth].[usp_AUTH_Session_Create]
    @SessionId                NVARCHAR(64),
    @UserId                   BIGINT,
    @RefreshTokenHash         NVARCHAR(256),
    @AccessTokenExpiresAtUtc  DATETIME2(3),
    @RefreshTokenExpiresAtUtc DATETIME2(3),
    @DeviceInfo               NVARCHAR(256) = NULL,
    @IpAddress                NVARCHAR(45)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    INSERT INTO [auth].[UserSessions]
    (
        [SessionId],
        [UserId],
        [RefreshTokenHash],
        [AccessTokenExpiresAtUtc],
        [RefreshTokenExpiresAtUtc],
        [DeviceInfo],
        [IpAddress],
        [IsRevoked],
        [CreatedAtUtc],
        [LastActivityAtUtc]
    )
    VALUES
    (
        @SessionId,
        @UserId,
        @RefreshTokenHash,
        @AccessTokenExpiresAtUtc,
        @RefreshTokenExpiresAtUtc,
        @DeviceInfo,
        @IpAddress,
        0,
        @NowUtc,
        @NowUtc
    );

    SELECT
        @SessionId                AS [SessionId],
        @UserId                   AS [UserId],
        @AccessTokenExpiresAtUtc  AS [AccessTokenExpiresAtUtc],
        @RefreshTokenExpiresAtUtc AS [RefreshTokenExpiresAtUtc],
        @NowUtc                   AS [CreatedAtUtc];
END;
GO
