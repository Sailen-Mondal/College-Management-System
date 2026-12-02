-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Returns active navigation MenuItems authorized by the user's RolePermissions or SUPER_ADMIN role (FR-AUTH-03).

CREATE PROCEDURE [auth].[usp_AUTH_Menu_GetByUser]
    @UserId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsUserActive BIT = 0;
    SELECT @IsUserActive = [IsActive]
    FROM [auth].[Users]
    WHERE [UserId] = @UserId;

    IF @IsUserActive <> 1
    BEGIN
        SELECT
            [MenuItemId],
            [ParentMenuItemId],
            [ModuleCode],
            [Title],
            [IconSvgKey],
            [AreaName],
            [ControllerName],
            [ActionName],
            [RouteUrl],
            [RequiredPermissionCode],
            [DisplayOrder]
        FROM [auth].[MenuItems]
        WHERE 1 = 0;
        RETURN;
    END;

    DECLARE @IsSuperAdmin BIT = 0;
    IF EXISTS
    (
        SELECT 1
        FROM [auth].[UserRoles] AS ur
        INNER JOIN [auth].[Roles] AS r
            ON r.[RoleId] = ur.[RoleId]
        WHERE ur.[UserId] = @UserId
          AND r.[RoleCode] = N'SUPER_ADMIN'
          AND r.[IsActive] = 1
    )
    BEGIN
        SET @IsSuperAdmin = 1;
    END;

    SELECT
        m.[MenuItemId],
        m.[ParentMenuItemId],
        m.[ModuleCode],
        m.[Title],
        m.[IconSvgKey],
        m.[AreaName],
        m.[ControllerName],
        m.[ActionName],
        m.[RouteUrl],
        m.[RequiredPermissionCode],
        m.[DisplayOrder]
    FROM [auth].[MenuItems] AS m
    WHERE m.[IsActive] = 1
      AND (
            m.[RequiredPermissionCode] IS NULL
            OR @IsSuperAdmin = 1
            OR EXISTS
            (
                SELECT 1
                FROM [auth].[UserRoles] AS ur
                INNER JOIN [auth].[Roles] AS r
                    ON r.[RoleId] = ur.[RoleId]
                   AND r.[IsActive] = 1
                INNER JOIN [auth].[RolePermissions] AS rp
                    ON rp.[RoleId] = r.[RoleId]
                INNER JOIN [auth].[Permissions] AS p
                    ON p.[PermissionId] = rp.[PermissionId]
                   AND p.[IsActive] = 1
                WHERE ur.[UserId] = @UserId
                  AND p.[PermissionCode] = m.[RequiredPermissionCode]
            )
          )
    ORDER BY
        CASE WHEN m.[ParentMenuItemId] IS NULL THEN 0 ELSE 1 END ASC,
        m.[DisplayOrder] ASC,
        m.[MenuItemId] ASC;
END;
GO
