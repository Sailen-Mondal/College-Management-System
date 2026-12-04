-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Section-scoped student attendance roster cache decoupled until SIS student tables merge (FR-ATT-01).

CREATE TABLE [att].[StudentRosters]
(
    [RosterId]       BIGINT        IDENTITY(1, 1) NOT NULL,
    [StudentId]      BIGINT        NOT NULL,
    [EnrolmentNo]    NVARCHAR(32)  NOT NULL,
    [StudentName]    NVARCHAR(150) NOT NULL,
    [SectionId]      BIGINT        NOT NULL,
    [AcademicYearId] BIGINT        NOT NULL,
    [LabBatchCode]   NVARCHAR(8)   NOT NULL CONSTRAINT [DF_att_StudentRosters_LabBatch] DEFAULT (N'ALL'),
    [StudentEmail]   NVARCHAR(256) NULL,
    [ParentMobile]   NVARCHAR(32)  NULL,
    [IsActive]       BIT           NOT NULL CONSTRAINT [DF_att_StudentRosters_IsActive] DEFAULT (1),
    CONSTRAINT [PK_att_StudentRosters] PRIMARY KEY CLUSTERED ([RosterId] ASC),
    CONSTRAINT [FK_att_StudentRosters_Section] FOREIGN KEY ([SectionId]) REFERENCES [mst].[Sections] ([SectionId]),
    CONSTRAINT [FK_att_StudentRosters_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [UQ_att_StudentRosters_StudentSection] UNIQUE NONCLUSTERED ([StudentId] ASC, [SectionId] ASC, [AcademicYearId] ASC),
    CONSTRAINT [CK_att_StudentRosters_LabBatch] CHECK ([LabBatchCode] IN (N'ALL', N'A', N'B', N'C'))
);
GO
