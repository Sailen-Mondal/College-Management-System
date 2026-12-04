-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Maps parent portal user accounts to one or more ward StudentIds for strict IDOR enforcement (FR-POR-03).

CREATE TABLE [sis].[ParentStudentMap]
(
    [ParentMapId]  BIGINT       IDENTITY(1, 1) NOT NULL,
    [ParentUserId] BIGINT       NOT NULL,
    [StudentId]    BIGINT       NOT NULL,
    [Relationship] NVARCHAR(24) NOT NULL CONSTRAINT [DF_sis_ParentMap_Rel] DEFAULT (N'Guardian'),
    [IsPrimary]    BIT          NOT NULL CONSTRAINT [DF_sis_ParentMap_Primary] DEFAULT (1),
    [CreatedAtUtc] DATETIME2(3) NOT NULL CONSTRAINT [DF_sis_ParentMap_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_sis_ParentStudentMap] PRIMARY KEY CLUSTERED ([ParentMapId] ASC),
    CONSTRAINT [UQ_sis_ParentStudentMap] UNIQUE ([ParentUserId], [StudentId]),
    CONSTRAINT [FK_sis_ParentMap_User] FOREIGN KEY ([ParentUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_sis_ParentMap_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId])
);
GO
