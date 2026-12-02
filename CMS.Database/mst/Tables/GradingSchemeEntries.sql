-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Grading scheme bands, grade points, and pass criteria per regulation (FR-MST-03).

CREATE TABLE [mst].[GradingSchemeEntries]
(
    [GradingSchemeEntryId] BIGINT        IDENTITY(1, 1) NOT NULL,
    [RegulationId]         BIGINT        NOT NULL,
    [GradeLetter]          NVARCHAR(8)   NOT NULL,
    [GradePoint]           DECIMAL(4, 2) NOT NULL,
    [MinPercent]           DECIMAL(5, 2) NOT NULL,
    [MaxPercent]           DECIMAL(5, 2) NOT NULL,
    [IsPassGrade]          BIT           NOT NULL CONSTRAINT [DF_mst_GradingSchemeEntries_IsPassGrade] DEFAULT (1),
    [Description]          NVARCHAR(64)  NULL,
    CONSTRAINT [PK_mst_GradingSchemeEntries] PRIMARY KEY CLUSTERED ([GradingSchemeEntryId] ASC),
    CONSTRAINT [FK_mst_GradingSchemeEntries_Regulation] FOREIGN KEY ([RegulationId]) REFERENCES [mst].[Regulations] ([RegulationId]),
    CONSTRAINT [UQ_mst_GradingSchemeEntries_RegLetter] UNIQUE NONCLUSTERED ([RegulationId] ASC, [GradeLetter] ASC),
    CONSTRAINT [CK_mst_GradingSchemeEntries_Range] CHECK ([MinPercent] >= 0 AND [MinPercent] <= [MaxPercent] AND [MaxPercent] <= 100),
    CONSTRAINT [CK_mst_GradingSchemeEntries_Point] CHECK ([GradePoint] >= 0 AND [GradePoint] <= 10)
);
GO
