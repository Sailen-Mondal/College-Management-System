-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Core user identity table storing PBKDF2-SHA256 credentials, lockout state, and optional domain link IDs (FR-AUTH-01, FR-AUTH-05, FR-AUTH-06).

CREATE TABLE [auth].[Users]
(
    [UserId]               BIGINT        IDENTITY(1, 1) NOT NULL,
    [Username]             NVARCHAR(100) NOT NULL,
    [Email]                NVARCHAR(256) NOT NULL,
    [FullName]             NVARCHAR(150) NOT NULL,
    [PasswordHash]         NVARCHAR(512) NOT NULL,
    [PasswordSalt]         NVARCHAR(128) NOT NULL,
    [DepartmentId]         BIGINT        NULL,
    [StudentId]            BIGINT        NULL,
    [FacultyId]            BIGINT        NULL,
    [IsActive]             BIT           NOT NULL CONSTRAINT [DF_auth_Users_IsActive] DEFAULT (1),
    [MustChangePassword]   BIT           NOT NULL CONSTRAINT [DF_auth_Users_MustChangePassword] DEFAULT (0),
    [IsTwoFactorEnabled]   BIT           NOT NULL CONSTRAINT [DF_auth_Users_IsTwoFactorEnabled] DEFAULT (0),
    [FailedLoginCount]     INT           NOT NULL CONSTRAINT [DF_auth_Users_FailedLoginCount] DEFAULT (0),
    [LockoutEndUtc]        DATETIME2(3)  NULL,
    [LastLoginAtUtc]       DATETIME2(3)  NULL,
    [PasswordUpdatedAtUtc] DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_Users_PasswordUpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [CreatedAtUtc]         DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_Users_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]         DATETIME2(3)  NOT NULL CONSTRAINT [DF_auth_Users_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_auth_Users] PRIMARY KEY CLUSTERED ([UserId] ASC),
    CONSTRAINT [UQ_auth_Users_Username] UNIQUE NONCLUSTERED ([Username] ASC),
    CONSTRAINT [UQ_auth_Users_Email] UNIQUE NONCLUSTERED ([Email] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_auth_Users_IsActive]
    ON [auth].[Users] ([IsActive] ASC)
    INCLUDE ([Username], [Email], [FullName]);
GO
