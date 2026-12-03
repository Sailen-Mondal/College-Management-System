-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores audience targeting rules per notice by role, department, program, and batch (FR-COM-01).

CREATE TABLE [comm].[NoticeTargets]
(
    [NoticeTargetId] BIGINT       IDENTITY(1, 1) NOT NULL,
    [NoticeId]       BIGINT       NOT NULL,
    [TargetRoleCode] NVARCHAR(64) NULL,
    [DepartmentId]   BIGINT       NULL,
    [ProgramId]      BIGINT       NULL,
    [BatchLabel]     NVARCHAR(64) NULL,
    [CreatedAtUtc]   DATETIME2(3) NOT NULL CONSTRAINT [DF_comm_NoticeTargets_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_NoticeTargets] PRIMARY KEY CLUSTERED ([NoticeTargetId] ASC),
    CONSTRAINT [FK_comm_NoticeTargets_Notice] FOREIGN KEY ([NoticeId]) REFERENCES [comm].[Notices] ([NoticeId]) ON DELETE CASCADE,
    CONSTRAINT [FK_comm_NoticeTargets_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [FK_comm_NoticeTargets_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId])
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_NoticeTargets_Notice]
    ON [comm].[NoticeTargets] ([NoticeId] ASC)
    INCLUDE ([TargetRoleCode], [DepartmentId], [ProgramId], [BatchLabel]);
GO
