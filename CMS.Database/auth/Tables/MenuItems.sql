-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: DB-driven hierarchical navigation menu items filtered by user permissions (FR-AUTH-03).

CREATE TABLE [auth].[MenuItems]
(
    [MenuItemId]             INT           IDENTITY(1, 1) NOT NULL,
    [ParentMenuItemId]       INT           NULL,
    [ModuleCode]             NVARCHAR(32)  NOT NULL,
    [Title]                  NVARCHAR(100) NOT NULL,
    [IconSvgKey]             NVARCHAR(64)  NULL,
    [AreaName]               NVARCHAR(64)  NULL,
    [ControllerName]         NVARCHAR(64)  NULL,
    [ActionName]             NVARCHAR(64)  NULL,
    [RouteUrl]               NVARCHAR(256) NULL,
    [RequiredPermissionCode] NVARCHAR(128) NULL,
    [DisplayOrder]           INT           NOT NULL CONSTRAINT [DF_auth_MenuItems_DisplayOrder] DEFAULT (0),
    [IsActive]               BIT           NOT NULL CONSTRAINT [DF_auth_MenuItems_IsActive] DEFAULT (1),
    CONSTRAINT [PK_auth_MenuItems] PRIMARY KEY CLUSTERED ([MenuItemId] ASC),
    CONSTRAINT [FK_auth_MenuItems_Parent] FOREIGN KEY ([ParentMenuItemId])
        REFERENCES [auth].[MenuItems] ([MenuItemId])
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_MenuItems_ActiveOrder]
    ON [auth].[MenuItems] ([IsActive] ASC, [DisplayOrder] ASC, [MenuItemId] ASC)
    INCLUDE ([ParentMenuItemId], [ModuleCode], [Title], [RequiredPermissionCode]);
GO
