-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Atomically rotates a session refresh token with a 15-second grace window and reuse-detection revocation (FR-AUTH-02).

CREATE PROCEDURE [auth].[usp_AUTH_Session_Rotate]
    @SessionId                   NVARCHAR(64),
    @PresentedRefreshTokenHash   NVARCHAR(256),
    @NewRefreshTokenHash         NVARCHAR(256),
    @NewAccessTokenExpiresAtUtc  DATETIME2(3),
    @NewRefreshTokenExpiresAtUtc DATETIME2(3),
    @GraceWindowSeconds          INT = 15
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @GraceWindowSeconds IS NULL OR @GraceWindowSeconds < 0 SET @GraceWindowSeconds = 15;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @RotationStatus NVARCHAR(32) = N'NotFound';
    DECLARE @UserId BIGINT = NULL;
    DECLARE @CurrentHash NVARCHAR(256) = NULL;
    DECLARE @PreviousHash NVARCHAR(256) = NULL;
    DECLARE @PreviousGraceUntilUtc DATETIME2(3) = NULL;
    DECLARE @IsRevoked BIT = 0;
    DECLARE @CurrentAccessExp DATETIME2(3) = NULL;
    DECLARE @CurrentRefreshExp DATETIME2(3) = NULL;
    DECLARE @ResultAccessExp DATETIME2(3) = NULL;
    DECLARE @ResultRefreshExp DATETIME2(3) = NULL;
    DECLARE @ResultGraceUntilUtc DATETIME2(3) = NULL;

    BEGIN TRAN;

    SELECT
        @UserId                = [UserId],
        @CurrentHash           = [RefreshTokenHash],
        @PreviousHash          = [PreviousRefreshTokenHash],
        @PreviousGraceUntilUtc = [PreviousTokenGraceUntilUtc],
        @IsRevoked             = [IsRevoked],
        @CurrentAccessExp      = [AccessTokenExpiresAtUtc],
        @CurrentRefreshExp     = [RefreshTokenExpiresAtUtc]
    FROM [auth].[UserSessions] WITH (UPDLOCK, HOLDLOCK)
    WHERE [SessionId] = @SessionId;

    IF @UserId IS NULL
    BEGIN
        SET @RotationStatus = N'NotFound';
    END
    ELSE IF @IsRevoked = 1
    BEGIN
        SET @RotationStatus = N'Revoked';
    END
    ELSE IF @CurrentRefreshExp <= @NowUtc
    BEGIN
        SET @RotationStatus = N'Expired';
    END
    ELSE IF @CurrentHash = @PresentedRefreshTokenHash
    BEGIN
        SET @ResultGraceUntilUtc = DATEADD(SECOND, @GraceWindowSeconds, @NowUtc);
        SET @ResultAccessExp = @NewAccessTokenExpiresAtUtc;
        SET @ResultRefreshExp = @NewRefreshTokenExpiresAtUtc;

        UPDATE [auth].[UserSessions]
        SET
            [PreviousRefreshTokenHash]   = @CurrentHash,
            [PreviousTokenGraceUntilUtc] = @ResultGraceUntilUtc,
            [RefreshTokenHash]           = @NewRefreshTokenHash,
            [AccessTokenExpiresAtUtc]    = @NewAccessTokenExpiresAtUtc,
            [RefreshTokenExpiresAtUtc]   = @NewRefreshTokenExpiresAtUtc,
            [LastActivityAtUtc]          = @NowUtc
        WHERE [SessionId] = @SessionId;

        SET @RotationStatus = N'Rotated';
    END
    ELSE IF @PreviousHash IS NOT NULL
        AND @PreviousHash = @PresentedRefreshTokenHash
        AND @PreviousGraceUntilUtc IS NOT NULL
        AND @PreviousGraceUntilUtc >= @NowUtc
    BEGIN
        SET @ResultGraceUntilUtc = @PreviousGraceUntilUtc;
        SET @ResultAccessExp = @NewAccessTokenExpiresAtUtc;
        SET @ResultRefreshExp = @CurrentRefreshExp;

        UPDATE [auth].[UserSessions]
        SET
            [AccessTokenExpiresAtUtc] = @NewAccessTokenExpiresAtUtc,
            [LastActivityAtUtc]       = @NowUtc
        WHERE [SessionId] = @SessionId;

        SET @RotationStatus = N'GraceWindowAccepted';
    END
    ELSE
    BEGIN
        -- Revoke session immediately when a stale or unknown refresh token is replayed.
        UPDATE [auth].[UserSessions]
        SET
            [IsRevoked]         = 1,
            [RevokedAtUtc]      = @NowUtc,
            [LastActivityAtUtc] = @NowUtc
        WHERE [SessionId] = @SessionId;

        SET @RotationStatus = N'ReuseDetected';
    END;

    COMMIT TRAN;

    SELECT
        @RotationStatus      AS [RotationStatus],
        @SessionId           AS [SessionId],
        @UserId              AS [UserId],
        @ResultAccessExp     AS [AccessTokenExpiresAtUtc],
        @ResultRefreshExp    AS [RefreshTokenExpiresAtUtc],
        @ResultGraceUntilUtc AS [PreviousTokenGraceUntilUtc];
END;
GO
