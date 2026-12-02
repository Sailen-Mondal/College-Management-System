-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Stores fine-grained module permissions mapped to RBAC roles and navigation menu items (FR-AUTH-03).

CREATE TABLE [auth].[Permissions]
(
    [PermissionId]   INT           IDENTITY(1, 1) NOT NULL,
    [PermissionCode] NVARCHAR(128) NOT NULL,
    [ModuleCode]     NVARCHAR(32)  NOT NULL,
    [Description]    NVARCHAR(256) NULL,
    [IsActive]       BIT           NOT NULL CONSTRAINT [DF_auth_Permissions_IsActive] DEFAULT (1),
    CONSTRAINT [PK_auth_Permissions] PRIMARY KEY CLUSTERED ([PermissionId] ASC),
    CONSTRAINT [UQ_auth_Permissions_PermissionCode] UNIQUE NONCLUSTERED ([PermissionCode] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_Permissions_ModuleCode]
    ON [auth].[Permissions] ([ModuleCode] ASC, [IsActive] ASC);
GO
