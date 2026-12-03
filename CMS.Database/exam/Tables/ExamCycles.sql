-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Defines semester examination cycles and result publication status (FR-EXM-01, FR-EXM-07).

CREATE TABLE [exam].[ExamCycles]
(
    [ExamCycleId]      BIGINT        IDENTITY(1, 1) NOT NULL,
    [CycleCode]        NVARCHAR(32)  NOT NULL,
    [CycleName]        NVARCHAR(150) NOT NULL,
    [AcademicYearId]   BIGINT        NOT NULL,
    [SemesterNumber]   INT           NOT NULL,
    [RegulationId]     BIGINT        NOT NULL,
    [StartDate]        DATE          NOT NULL,
    [EndDate]          DATE          NOT NULL,
    [ResultsPublished] BIT           NOT NULL CONSTRAINT [DF_exam_Cycles_Published] DEFAULT (0),
    [PublishedAtUtc]   DATETIME2(3)  NULL,
    [IsActive]         BIT           NOT NULL CONSTRAINT [DF_exam_Cycles_IsActive] DEFAULT (1),
    CONSTRAINT [PK_exam_ExamCycles] PRIMARY KEY CLUSTERED ([ExamCycleId] ASC),
    CONSTRAINT [UQ_exam_ExamCycles_Code] UNIQUE ([CycleCode]),
    CONSTRAINT [FK_exam_Cycles_Year] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_exam_Cycles_Regulation] FOREIGN KEY ([RegulationId]) REFERENCES [mst].[Regulations] ([RegulationId])
);
GO
