-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Many-to-many assignment of RBAC roles to user accounts (FR-AUTH-03, FR-AUTH-06).

CREATE TABLE [auth].[UserRoles]
(
    [UserId] BIGINT NOT NULL,
    [RoleId] INT    NOT NULL,
    CONSTRAINT [PK_auth_UserRoles] PRIMARY KEY CLUSTERED ([UserId] ASC, [RoleId] ASC),
    CONSTRAINT [FK_auth_UserRoles_Users] FOREIGN KEY ([UserId])
        REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_auth_UserRoles_Roles] FOREIGN KEY ([RoleId])
        REFERENCES [auth].[Roles] ([RoleId])
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_UserRoles_RoleId]
    ON [auth].[UserRoles] ([RoleId] ASC);
GO
