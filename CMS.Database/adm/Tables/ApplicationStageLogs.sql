-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores scrutiny stage audit history for admission applications (FR-ADM-04, FR-ADM-07).

CREATE TABLE [adm].[ApplicationStageLogs]
(
    [LogId]         BIGINT        IDENTITY(1, 1) NOT NULL,
    [ApplicationId] BIGINT        NOT NULL,
    [FromStatus]    NVARCHAR(24)  NULL,
    [ToStatus]      NVARCHAR(24)  NOT NULL,
    [Remarks]       NVARCHAR(300) NULL,
    [ActorUserId]   BIGINT        NULL,
    [LoggedAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_adm_StageLogs_LoggedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_adm_ApplicationStageLogs] PRIMARY KEY CLUSTERED ([LogId] ASC),
    CONSTRAINT [FK_adm_StageLogs_App] FOREIGN KEY ([ApplicationId]) REFERENCES [adm].[Applications] ([ApplicationId])
);
GO
