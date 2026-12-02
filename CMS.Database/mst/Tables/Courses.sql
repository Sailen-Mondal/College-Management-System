-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Master table of courses and subjects with credits, type, and marks weightage (FR-MST-02).

CREATE TABLE [mst].[Courses]
(
    [CourseId]         BIGINT        IDENTITY(1, 1) NOT NULL,
    [DepartmentId]     BIGINT        NOT NULL,
    [ProgramId]        BIGINT        NULL,
    [CourseCode]       NVARCHAR(32)  NOT NULL,
    [CourseTitle]      NVARCHAR(200) NOT NULL,
    [CourseType]       NVARCHAR(24)  NOT NULL,
    [SemesterNumber]   INT           NOT NULL,
    [Credits]          DECIMAL(4, 2) NOT NULL,
    [MaxInternalMarks] INT           NOT NULL CONSTRAINT [DF_mst_Courses_MaxInternal] DEFAULT (40),
    [MaxExternalMarks] INT           NOT NULL CONSTRAINT [DF_mst_Courses_MaxExternal] DEFAULT (60),
    [IsActive]         BIT           NOT NULL CONSTRAINT [DF_mst_Courses_IsActive] DEFAULT (1),
    [CreatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Courses_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Courses_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_Courses] PRIMARY KEY CLUSTERED ([CourseId] ASC),
    CONSTRAINT [FK_mst_Courses_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [FK_mst_Courses_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId]),
    CONSTRAINT [UQ_mst_Courses_Code] UNIQUE NONCLUSTERED ([CourseCode] ASC),
    CONSTRAINT [CK_mst_Courses_Type] CHECK ([CourseType] IN (N'Theory', N'Lab', N'Project', N'Elective')),
    CONSTRAINT [CK_mst_Courses_Semester] CHECK ([SemesterNumber] >= 1 AND [SemesterNumber] <= 12),
    CONSTRAINT [CK_mst_Courses_Credits] CHECK ([Credits] >= 0 AND [Credits] <= 20),
    CONSTRAINT [CK_mst_Courses_Marks] CHECK ([MaxInternalMarks] >= 0 AND [MaxExternalMarks] >= 0)
);
GO
