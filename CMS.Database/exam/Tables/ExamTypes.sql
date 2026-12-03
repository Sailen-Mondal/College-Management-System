-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Defines assessment exam types and weightage rules (FR-EXM-01).

CREATE TABLE [exam].[ExamTypes]
(
    [ExamTypeId]       BIGINT        IDENTITY(1, 1) NOT NULL,
    [TypeCode]         NVARCHAR(24)  NOT NULL,
    [TypeName]         NVARCHAR(100) NOT NULL,
    [WeightagePercent] DECIMAL(5, 2) NOT NULL,
    [MaxMarks]         DECIMAL(6, 2) NOT NULL,
    [PassingPercent]   DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_exam_Types_PassPct] DEFAULT (40.00),
    [IsActive]         BIT           NOT NULL CONSTRAINT [DF_exam_Types_IsActive] DEFAULT (1),
    CONSTRAINT [PK_exam_ExamTypes] PRIMARY KEY CLUSTERED ([ExamTypeId] ASC),
    CONSTRAINT [UQ_exam_ExamTypes_Code] UNIQUE ([TypeCode])
);
GO
