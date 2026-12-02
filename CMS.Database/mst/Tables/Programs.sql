-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Master table of UG/PG/Diploma academic programs mapped to departments (FR-MST-02).

CREATE TABLE [mst].[Programs]
(
    [ProgramId]      BIGINT        IDENTITY(1, 1) NOT NULL,
    [DepartmentId]   BIGINT        NOT NULL,
    [ProgramCode]    NVARCHAR(32)  NOT NULL,
    [ProgramName]    NVARCHAR(150) NOT NULL,
    [DegreeLevel]    NVARCHAR(16)  NOT NULL,
    [DurationYears]  INT           NOT NULL,
    [TotalSemesters] INT           NOT NULL,
    [IntakeCapacity] INT           NOT NULL CONSTRAINT [DF_mst_Programs_IntakeCapacity] DEFAULT (60),
    [IsActive]       BIT           NOT NULL CONSTRAINT [DF_mst_Programs_IsActive] DEFAULT (1),
    [CreatedAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Programs_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Programs_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_Programs] PRIMARY KEY CLUSTERED ([ProgramId] ASC),
    CONSTRAINT [FK_mst_Programs_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [UQ_mst_Programs_Code] UNIQUE NONCLUSTERED ([ProgramCode] ASC),
    CONSTRAINT [CK_mst_Programs_DegreeLevel] CHECK ([DegreeLevel] IN (N'UG', N'PG', N'DIPLOMA', N'PHD')),
    CONSTRAINT [CK_mst_Programs_Duration] CHECK ([DurationYears] >= 1 AND [DurationYears] <= 6),
    CONSTRAINT [CK_mst_Programs_Semesters] CHECK ([TotalSemesters] >= 1 AND [TotalSemesters] <= 12),
    CONSTRAINT [CK_mst_Programs_Intake] CHECK ([IntakeCapacity] >= 0)
);
GO
