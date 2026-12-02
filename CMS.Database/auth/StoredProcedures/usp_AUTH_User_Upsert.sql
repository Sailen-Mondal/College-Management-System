-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Inserts or updates a user account and synchronizes assigned RBAC roles from @RoleCodesCsv (FR-AUTH-03, FR-AUTH-06).

CREATE PROCEDURE [auth].[usp_AUTH_User_Upsert]
    @UserId             BIGINT        = NULL,
    @Username           NVARCHAR(100),
    @Email              NVARCHAR(256),
    @FullName           NVARCHAR(150),
    @PasswordHash       NVARCHAR(512) = NULL,
    @PasswordSalt       NVARCHAR(128) = NULL,
    @DepartmentId       BIGINT        = NULL,
    @StudentId          BIGINT        = NULL,
    @FacultyId          BIGINT        = NULL,
    @IsActive           BIT           = 1,
    @MustChangePassword BIT           = 1,
    @IsTwoFactorEnabled BIT           = 0,
    @RoleCodesCsv       NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @TargetUserId BIGINT = @UserId;

    IF @TargetUserId IS NULL
       AND (
            @PasswordHash IS NULL OR LTRIM(RTRIM(@PasswordHash)) = N''
            OR @PasswordSalt IS NULL OR LTRIM(RTRIM(@PasswordSalt)) = N''
           )
    BEGIN
        THROW 50001, N'PasswordHash and PasswordSalt are required when creating a user.', 1;
    END;

    DECLARE @RequestedRoles TABLE
    (
        [RoleCode] NVARCHAR(64) NOT NULL PRIMARY KEY
    );

    IF @RoleCodesCsv IS NOT NULL
    BEGIN
        INSERT INTO @RequestedRoles ([RoleCode])
        SELECT DISTINCT UPPER(LTRIM(RTRIM([value])))
        FROM STRING_SPLIT(@RoleCodesCsv, N',')
        WHERE LTRIM(RTRIM([value])) <> N'';

        IF EXISTS
        (
            SELECT 1
            FROM @RequestedRoles AS req
            LEFT JOIN [auth].[Roles] AS r
                ON r.[RoleCode] = req.[RoleCode]
               AND r.[IsActive] = 1
            WHERE r.[RoleId] IS NULL
        )
        BEGIN
            THROW 50002, N'One or more specified role codes do not exist or are inactive.', 1;
        END;
    END;

    BEGIN TRAN;

    IF EXISTS
    (
        SELECT 1
        FROM [auth].[Users]
        WHERE [Username] = @Username
          AND (@TargetUserId IS NULL OR [UserId] <> @TargetUserId)
    )
    BEGIN
        THROW 50409, N'Username is already in use.', 1;
    END;

    IF EXISTS
    (
        SELECT 1
        FROM [auth].[Users]
        WHERE [Email] = @Email
          AND (@TargetUserId IS NULL OR [UserId] <> @TargetUserId)
    )
    BEGIN
        THROW 50409, N'Email address is already in use.', 1;
    END;

    IF @TargetUserId IS NULL
    BEGIN
        INSERT INTO [auth].[Users]
        (
            [Username],
            [Email],
            [FullName],
            [PasswordHash],
            [PasswordSalt],
            [DepartmentId],
            [StudentId],
            [FacultyId],
            [IsActive],
            [MustChangePassword],
            [IsTwoFactorEnabled],
            [FailedLoginCount],
            [LockoutEndUtc],
            [PasswordUpdatedAtUtc],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @Username,
            @Email,
            @FullName,
            @PasswordHash,
            @PasswordSalt,
            @DepartmentId,
            @StudentId,
            @FacultyId,
            @IsActive,
            @MustChangePassword,
            @IsTwoFactorEnabled,
            0,
            NULL,
            @NowUtc,
            @NowUtc,
            @NowUtc
        );

        SET @TargetUserId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM [auth].[Users] WHERE [UserId] = @TargetUserId)
        BEGIN
            THROW 50003, N'Target user account was not found.', 1;
        END;

        UPDATE [auth].[Users]
        SET
            [Username]             = @Username,
            [Email]                = @Email,
            [FullName]             = @FullName,
            [PasswordHash]         = COALESCE(@PasswordHash, [PasswordHash]),
            [PasswordSalt]         = COALESCE(@PasswordSalt, [PasswordSalt]),
            [DepartmentId]         = @DepartmentId,
            [StudentId]            = @StudentId,
            [FacultyId]            = @FacultyId,
            [IsActive]             = @IsActive,
            [MustChangePassword]   = @MustChangePassword,
            [IsTwoFactorEnabled]   = @IsTwoFactorEnabled,
            [PasswordUpdatedAtUtc] = CASE WHEN @PasswordHash IS NOT NULL THEN @NowUtc ELSE [PasswordUpdatedAtUtc] END,
            [UpdatedAtUtc]         = @NowUtc
        WHERE [UserId] = @TargetUserId;

        IF @IsActive = 0
        BEGIN
            UPDATE [auth].[UserSessions]
            SET
                [IsRevoked]         = 1,
                [RevokedAtUtc]      = @NowUtc,
                [LastActivityAtUtc] = @NowUtc
            WHERE [UserId] = @TargetUserId
              AND [IsRevoked] = 0;
        END;
    END;

    IF @RoleCodesCsv IS NOT NULL
    BEGIN
        DELETE ur
        FROM [auth].[UserRoles] AS ur
        INNER JOIN [auth].[Roles] AS r
            ON r.[RoleId] = ur.[RoleId]
        WHERE ur.[UserId] = @TargetUserId
          AND NOT EXISTS
          (
              SELECT 1
              FROM @RequestedRoles AS req
              WHERE req.[RoleCode] = r.[RoleCode]
          );

        INSERT INTO [auth].[UserRoles] ([UserId], [RoleId])
        SELECT @TargetUserId, r.[RoleId]
        FROM @RequestedRoles AS req
        INNER JOIN [auth].[Roles] AS r
            ON r.[RoleCode] = req.[RoleCode]
           AND r.[IsActive] = 1
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM [auth].[UserRoles] AS ur
            WHERE ur.[UserId] = @TargetUserId
              AND ur.[RoleId] = r.[RoleId]
        );
    END;

    COMMIT TRAN;

    SELECT @TargetUserId AS [UserId];
END;
GO
