-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Lists RBAC roles along with their assigned active permission codes (FR-AUTH-03, FR-AUTH-06).

CREATE PROCEDURE [auth].[usp_AUTH_Role_List]
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.[RoleId],
        r.[RoleCode],
        r.[RoleName],
        r.[Description],
        r.[RequiresTwoFactor],
        r.[IsSystemRole],
        r.[IsActive],
        r.[CreatedAtUtc],
        permsAgg.[PermissionCodesCsv]
    FROM [auth].[Roles] AS r
    OUTER APPLY
    (
        SELECT
            STRING_AGG(CAST(p.[PermissionCode] AS NVARCHAR(MAX)), N',') WITHIN GROUP (ORDER BY p.[PermissionCode] ASC) AS [PermissionCodesCsv]
        FROM [auth].[RolePermissions] AS rp
        INNER JOIN [auth].[Permissions] AS p
            ON p.[PermissionId] = rp.[PermissionId]
           AND p.[IsActive] = 1
        WHERE rp.[RoleId] = r.[RoleId]
    ) AS permsAgg
    WHERE (@ActiveOnly = 0 OR r.[IsActive] = 1)
    ORDER BY r.[RoleId] ASC;
END;
GO
