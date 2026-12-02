-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Stores the 11 canonical RBAC roles and per-role two-factor authentication enforcement policy (FR-AUTH-03, FR-AUTH-07).

CREATE TABLE [auth].[Roles]
(
    [RoleId]            INT           IDENTITY(1, 1) NOT NULL,
    [RoleCode]          NVARCHAR(64)  NOT NULL,
    [RoleName]          NVARCHAR(100) NOT NULL,
    [Description]       NVARCHAR(256) NULL,
    [RequiresTwoFactor] BIT           NOT NULL CONSTRAINT [DF_auth_Roles_RequiresTwoFactor] DEFAULT (0),
    [IsSystemRole]      BIT           NOT NULL CONSTRAINT [DF_auth_Roles_IsSystemRole] DEFAULT (1),
    [IsActive]          BIT           NOT NULL CONSTRAINT [DF_auth_Roles_IsActive] DEFAULT (1),
    [CreatedAtUtc]      DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_Roles_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_auth_Roles] PRIMARY KEY CLUSTERED ([RoleId] ASC),
    CONSTRAINT [UQ_auth_Roles_RoleCode] UNIQUE NONCLUSTERED ([RoleCode] ASC)
);
GO
