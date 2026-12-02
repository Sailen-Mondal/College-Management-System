-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Idempotent MERGE seed data for Reports and Audit Log Viewer sub-menu items (FR-RPT-04).

DECLARE @ReportsParentId INT = (
    SELECT TOP (1) [MenuItemId]
    FROM [auth].[MenuItems]
    WHERE [ParentMenuItemId] IS NULL
      AND [ModuleCode] = N'RPT'
);

IF @ReportsParentId IS NOT NULL
BEGIN
    MERGE INTO [auth].[MenuItems] AS target
    USING (VALUES
        (@ReportsParentId, N'RPT', N'Audit Log Viewer', N'shield-check', N'Reports', N'Home', N'Index', N'/Reports', N'RPT.AUDIT.VIEW', 141)
    ) AS src ([ParentMenuItemId], [ModuleCode], [Title], [IconSvgKey], [AreaName], [ControllerName], [ActionName], [RouteUrl], [RequiredPermissionCode], [DisplayOrder])
    ON target.[ParentMenuItemId] = src.[ParentMenuItemId]
       AND target.[ModuleCode] = src.[ModuleCode]
       AND target.[Title] = src.[Title]
    WHEN MATCHED THEN
        UPDATE SET
            target.[IconSvgKey]             = src.[IconSvgKey],
            target.[AreaName]               = src.[AreaName],
            target.[ControllerName]         = src.[ControllerName],
            target.[ActionName]             = src.[ActionName],
            target.[RouteUrl]               = src.[RouteUrl],
            target.[RequiredPermissionCode] = src.[RequiredPermissionCode],
            target.[DisplayOrder]           = src.[DisplayOrder],
            target.[IsActive]               = 1
    WHEN NOT MATCHED THEN
        INSERT ([ParentMenuItemId], [ModuleCode], [Title], [IconSvgKey], [AreaName], [ControllerName], [ActionName], [RouteUrl], [RequiredPermissionCode], [DisplayOrder], [IsActive])
        VALUES (src.[ParentMenuItemId], src.[ModuleCode], src.[Title], src.[IconSvgKey], src.[AreaName], src.[ControllerName], src.[ActionName], src.[RouteUrl], src.[RequiredPermissionCode], src.[DisplayOrder], 1);
END;

PRINT N'[14_ReportsAudit_Menu_Seed] Idempotent Reports and Audit sub-menu applied.';
GO
