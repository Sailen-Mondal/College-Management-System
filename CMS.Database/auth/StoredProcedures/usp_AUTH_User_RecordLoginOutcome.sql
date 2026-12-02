-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Records login outcome in LoginHistory and updates failed login counter / 5-attempt lockout state on auth.Users (FR-AUTH-05, FR-AUTH-08).

CREATE PROCEDURE [auth].[usp_AUTH_User_RecordLoginOutcome]
    @UserId                 BIGINT        = NULL,
    @UsernameAttempted      NVARCHAR(150),
    @IsSuccess              BIT,
    @FailureReason          NVARCHAR(200) = NULL,
    @IpAddress              NVARCHAR(45)  = NULL,
    @UserAgent              NVARCHAR(256) = NULL,
    @MaxFailedAttempts      INT           = 5,
    @LockoutMinutes         INT           = 15,
    @IncrementFailedCounter BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @MaxFailedAttempts IS NULL OR @MaxFailedAttempts < 1 SET @MaxFailedAttempts = 5;
    IF @LockoutMinutes IS NULL OR @LockoutMinutes < 1 SET @LockoutMinutes = 15;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @FailedLoginCount INT = 0;
    DECLARE @LockoutEndUtc DATETIME2(3) = NULL;
    DECLARE @LoginHistoryId BIGINT = 0;

    BEGIN TRAN;

    IF @UserId IS NOT NULL
    BEGIN
        IF @IsSuccess = 1
        BEGIN
            UPDATE [auth].[Users]
            SET
                [FailedLoginCount] = 0,
                [LockoutEndUtc]    = NULL,
                [LastLoginAtUtc]   = @NowUtc,
                [UpdatedAtUtc]     = @NowUtc
            WHERE [UserId] = @UserId;
        END
        ELSE IF @IncrementFailedCounter = 1
        BEGIN
            UPDATE [auth].[Users]
            SET
                [FailedLoginCount] = CASE
                    WHEN [LockoutEndUtc] IS NOT NULL AND [LockoutEndUtc] <= @NowUtc THEN 1
                    ELSE [FailedLoginCount] + 1
                END,
                [LockoutEndUtc] = CASE
                    WHEN (
                        CASE
                            WHEN [LockoutEndUtc] IS NOT NULL AND [LockoutEndUtc] <= @NowUtc THEN 1
                            ELSE [FailedLoginCount] + 1
                        END
                    ) >= @MaxFailedAttempts
                        THEN DATEADD(MINUTE, @LockoutMinutes, @NowUtc)
                    WHEN [LockoutEndUtc] IS NOT NULL AND [LockoutEndUtc] <= @NowUtc
                        THEN NULL
                    ELSE [LockoutEndUtc]
                END,
                [UpdatedAtUtc] = @NowUtc
            WHERE [UserId] = @UserId;
        END;

        SELECT
            @FailedLoginCount = [FailedLoginCount],
            @LockoutEndUtc    = [LockoutEndUtc]
        FROM [auth].[Users]
        WHERE [UserId] = @UserId;
    END;

    INSERT INTO [auth].[LoginHistory]
    (
        [UserId],
        [UsernameAttempted],
        [IsSuccess],
        [FailureReason],
        [IpAddress],
        [UserAgent],
        [OccurredAtUtc]
    )
    VALUES
    (
        @UserId,
        @UsernameAttempted,
        @IsSuccess,
        @FailureReason,
        @IpAddress,
        @UserAgent,
        @NowUtc
    );

    SET @LoginHistoryId = CAST(SCOPE_IDENTITY() AS BIGINT);

    COMMIT TRAN;

    SELECT
        @FailedLoginCount AS [FailedLoginCount],
        @LockoutEndUtc    AS [LockoutEndUtc],
        @LoginHistoryId   AS [LoginHistoryId];
END;
GO
