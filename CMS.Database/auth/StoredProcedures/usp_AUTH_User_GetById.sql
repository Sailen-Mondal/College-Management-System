-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Retrieves a user account, credentials, roles, and permissions by UserId (FR-AUTH-04, FR-AUTH-06).

CREATE PROCEDURE [auth].[usp_AUTH_User_GetById]
    @UserId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.[UserId],
        u.[Username],
        u.[Email],
        u.[FullName],
        u.[PasswordHash],
        u.[PasswordSalt],
        u.[DepartmentId],
        u.[StudentId],
        u.[FacultyId],
        u.[IsActive],
        u.[MustChangePassword],
        u.[IsTwoFactorEnabled],
        ISNULL(rolesAgg.[RoleRequiresTwoFactor], CAST(0 AS BIT)) AS [RoleRequiresTwoFactor],
        u.[FailedLoginCount],
        u.[LockoutEndUtc],
        u.[LastLoginAtUtc],
        u.[PasswordUpdatedAtUtc],
        u.[CreatedAtUtc],
        u.[UpdatedAtUtc],
        rolesAgg.[RoleCodesCsv],
        permsAgg.[PermissionCodesCsv],
        wardsAgg.[WardStudentIdsCsv]
    FROM [auth].[Users] AS u
    OUTER APPLY
    (
        SELECT
            STRING_AGG(CAST(r.[RoleCode] AS NVARCHAR(MAX)), N',') WITHIN GROUP (ORDER BY r.[RoleCode] ASC) AS [RoleCodesCsv],
            CAST(ISNULL(MAX(CASE WHEN r.[RequiresTwoFactor] = 1 THEN 1 ELSE 0 END), 0) AS BIT) AS [RoleRequiresTwoFactor]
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
    OUTER APPLY
    (
        SELECT
            STRING_AGG(CAST(psm.[StudentId] AS NVARCHAR(20)), N',') WITHIN GROUP (ORDER BY psm.[IsPrimary] DESC, psm.[StudentId] ASC) AS [WardStudentIdsCsv]
        FROM [sis].[ParentStudentMap] AS psm
        WHERE psm.[ParentUserId] = u.[UserId]
    ) AS wardsAgg
    WHERE u.[UserId] = @UserId;
END;
GO
