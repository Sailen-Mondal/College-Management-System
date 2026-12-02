-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Defines academic sections and admission/class batches per program and academic year (FR-MST-02).

CREATE TABLE [mst].[Sections]
(
    [SectionId]      BIGINT       IDENTITY(1, 1) NOT NULL,
    [ProgramId]      BIGINT       NOT NULL,
    [AcademicYearId] BIGINT       NOT NULL,
    [SemesterNumber] INT          NOT NULL,
    [SectionCode]    NVARCHAR(32) NOT NULL,
    [BatchLabel]     NVARCHAR(32) NULL,
    [MaxStrength]    INT          NOT NULL CONSTRAINT [DF_mst_Sections_MaxStrength] DEFAULT (60),
    [IsActive]       BIT          NOT NULL CONSTRAINT [DF_mst_Sections_IsActive] DEFAULT (1),
    [CreatedAtUtc]   DATETIME2(3) NOT NULL CONSTRAINT [DF_mst_Sections_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_Sections] PRIMARY KEY CLUSTERED ([SectionId] ASC),
    CONSTRAINT [FK_mst_Sections_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId]),
    CONSTRAINT [FK_mst_Sections_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [UQ_mst_Sections_Key] UNIQUE NONCLUSTERED ([ProgramId] ASC, [AcademicYearId] ASC, [SemesterNumber] ASC, [SectionCode] ASC),
    CONSTRAINT [CK_mst_Sections_Semester] CHECK ([SemesterNumber] >= 1 AND [SemesterNumber] <= 12),
    CONSTRAINT [CK_mst_Sections_MaxStrength] CHECK ([MaxStrength] >= 1 AND [MaxStrength] <= 500)
);
GO
