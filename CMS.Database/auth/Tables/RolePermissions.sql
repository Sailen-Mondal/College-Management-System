-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Many-to-many mapping assigning granular permissions to RBAC roles (FR-AUTH-03).

CREATE TABLE [auth].[RolePermissions]
(
    [RoleId]       INT NOT NULL,
    [PermissionId] INT NOT NULL,
    CONSTRAINT [PK_auth_RolePermissions] PRIMARY KEY CLUSTERED ([RoleId] ASC, [PermissionId] ASC),
    CONSTRAINT [FK_auth_RolePermissions_Roles] FOREIGN KEY ([RoleId])
        REFERENCES [auth].[Roles] ([RoleId]),
    CONSTRAINT [FK_auth_RolePermissions_Permissions] FOREIGN KEY ([PermissionId])
        REFERENCES [auth].[Permissions] ([PermissionId])
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_RolePermissions_PermissionId]
    ON [auth].[RolePermissions] ([PermissionId] ASC);
GO
