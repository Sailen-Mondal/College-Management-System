-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Yearly partitioned audit log table (7-year retention) recording create/update/delete/approval actions and DPDP scrub state.

CREATE TABLE [audit].[AuditLog]
(
    [AuditLogId]    BIGINT         IDENTITY(1, 1) NOT NULL,
    [ModuleCode]    NVARCHAR(32)   NOT NULL,
    [EntityName]    NVARCHAR(128)  NOT NULL,
    [EntityId]      NVARCHAR(64)   NOT NULL,
    [Action]        NVARCHAR(32)   NOT NULL,
    [UserId]        BIGINT         NULL,
    [UserName]      NVARCHAR(150)  NULL,
    [UserRole]      NVARCHAR(64)   NULL,
    [OldValuesJson] NVARCHAR(MAX)  NULL,
    [NewValuesJson] NVARCHAR(MAX)  NULL,
    [IpAddress]     NVARCHAR(45)   NULL,
    [CorrelationId] NVARCHAR(64)   NULL,
    [IsPiiScrubbed] BIT            NOT NULL CONSTRAINT [DF_audit_AuditLog_IsPiiScrubbed] DEFAULT (0),
    [CreatedAtUtc]  DATETIME2(7)   NOT NULL CONSTRAINT [DF_audit_AuditLog_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_audit_AuditLog] PRIMARY KEY CLUSTERED ([AuditLogId] ASC, [CreatedAtUtc] ASC)
        ON [PS_AuditLog_Yearly]([CreatedAtUtc])
)
ON [PS_AuditLog_Yearly]([CreatedAtUtc]);
GO

CREATE NONCLUSTERED INDEX [IX_audit_AuditLog_Entity]
    ON [audit].[AuditLog] ([ModuleCode] ASC, [EntityName] ASC, [EntityId] ASC, [CreatedAtUtc] DESC)
    ON [PS_AuditLog_Yearly]([CreatedAtUtc]);
GO

CREATE NONCLUSTERED INDEX [IX_audit_AuditLog_User]
    ON [audit].[AuditLog] ([UserId] ASC, [CreatedAtUtc] DESC)
    WHERE ([UserId] IS NOT NULL)
    ON [PS_AuditLog_Yearly]([CreatedAtUtc]);
GO

CREATE NONCLUSTERED INDEX [IX_audit_AuditLog_CreatedAtUtc]
    ON [audit].[AuditLog] ([CreatedAtUtc] DESC, [AuditLogId] DESC)
    INCLUDE ([ModuleCode], [EntityName], [Action], [UserName])
    ON [PS_AuditLog_Yearly]([CreatedAtUtc]);
GO
