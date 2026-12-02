-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Retrieves a session and its associated active user, role, and permission claims by SessionId (FR-AUTH-02).

CREATE PROCEDURE [auth].[usp_AUTH_Session_GetById]
    @SessionId NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.[SessionId],
        s.[UserId],
        s.[RefreshTokenHash],
        s.[PreviousRefreshTokenHash],
        s.[PreviousTokenGraceUntilUtc],
        s.[AccessTokenExpiresAtUtc],
        s.[RefreshTokenExpiresAtUtc],
        s.[DeviceInfo],
        s.[IpAddress],
        s.[IsRevoked],
        s.[RevokedAtUtc],
        s.[CreatedAtUtc],
        s.[LastActivityAtUtc],
        u.[Username],
        u.[Email],
        u.[FullName],
        u.[IsActive] AS [UserIsActive],
        u.[DepartmentId],
        u.[StudentId],
        u.[FacultyId],
        u.[MustChangePassword],
        rolesAgg.[RoleCodesCsv],
        permsAgg.[PermissionCodesCsv]
    FROM [auth].[UserSessions] AS s
    INNER JOIN [auth].[Users] AS u
        ON u.[UserId] = s.[UserId]
    OUTER APPLY
    (
        SELECT
            STRING_AGG(CAST(r.[RoleCode] AS NVARCHAR(MAX)), N',') WITHIN GROUP (ORDER BY r.[RoleCode] ASC) AS [RoleCodesCsv]
        FROM [auth].[UserRoles] AS ur
        INNER JOIN [auth].[Roles] AS r
            ON r.[RoleId] = ur.[RoleId]
           AND r.[IsActive] = 1
        WHERE ur.[UserId] = u.[UserId]
    ) AS rolesAgg
    OUTER APPLY
    (
        SELECT
            STRING_AGG(CAST(dp.[PermissionCode] AS NVARCHAR(MAX)), N',') WITHIN GROUP (ORDER BY dp.[PermissionCode] ASC) AS [PermissionCodesCsv]
        FROM
        (
            SELECT DISTINCT p.[PermissionCode]
            FROM [auth].[UserRoles] AS ur
            INNER JOIN [auth].[Roles] AS r
                ON r.[RoleId] = ur.[RoleId]
               AND r.[IsActive] = 1
            INNER JOIN [auth].[RolePermissions] AS rp
                ON rp.[RoleId] = r.[RoleId]
            INNER JOIN [auth].[Permissions] AS p
                ON p.[PermissionId] = rp.[PermissionId]
               AND p.[IsActive] = 1
            WHERE ur.[UserId] = u.[UserId]
        ) AS dp
    ) AS permsAgg
    WHERE s.[SessionId] = @SessionId;
END;
GO
