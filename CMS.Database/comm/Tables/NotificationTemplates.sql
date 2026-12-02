-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores configurable Email, SMS, and In-App notification templates with TRAI DLT ID support (FR-COM-02).

CREATE TABLE [comm].[NotificationTemplates]
(
    [TemplateId]      BIGINT        IDENTITY(1, 1) NOT NULL,
    [TemplateCode]    NVARCHAR(64)  NOT NULL,
    [TemplateName]    NVARCHAR(150) NOT NULL,
    [Channel]         NVARCHAR(32)  NOT NULL,
    [SubjectTemplate] NVARCHAR(256) NULL,
    [BodyTemplate]    NVARCHAR(MAX) NOT NULL,
    [DltTemplateId]   NVARCHAR(64)  NULL,
    [IsActive]        BIT           NOT NULL CONSTRAINT [DF_comm_NotificationTemplates_IsActive] DEFAULT (1),
    [CreatedAtUtc]    DATETIME2(3)  NOT NULL CONSTRAINT [DF_comm_NotificationTemplates_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]    DATETIME2(3)  NOT NULL CONSTRAINT [DF_comm_NotificationTemplates_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_NotificationTemplates] PRIMARY KEY CLUSTERED ([TemplateId] ASC),
    CONSTRAINT [UQ_comm_NotificationTemplates_Code] UNIQUE NONCLUSTERED ([TemplateCode] ASC),
    CONSTRAINT [CK_comm_NotificationTemplates_Channel] CHECK ([Channel] IN (N'EMAIL', N'SMS', N'INAPP'))
);
GO
