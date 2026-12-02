-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Manages concurrent academic years and CR #2 lifecycle states (Draft, AdmissionsOpen, AcademicActive, Closing, Archived).

CREATE TABLE [mst].[AcademicYears]
(
    [AcademicYearId]   BIGINT        IDENTITY(1, 1) NOT NULL,
    [YearCode]         NVARCHAR(32)  NOT NULL,
    [YearName]         NVARCHAR(100) NOT NULL,
    [StartDate]        DATE          NOT NULL,
    [EndDate]          DATE          NOT NULL,
    [LifecycleState]   NVARCHAR(32)  NOT NULL CONSTRAINT [DF_mst_AcademicYears_LifecycleState] DEFAULT (N'Draft'),
    [IsCurrentDefault] BIT           NOT NULL CONSTRAINT [DF_mst_AcademicYears_IsCurrentDefault] DEFAULT (0),
    [CreatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_AcademicYears_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_AcademicYears_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_AcademicYears] PRIMARY KEY CLUSTERED ([AcademicYearId] ASC),
    CONSTRAINT [UQ_mst_AcademicYears_YearCode] UNIQUE NONCLUSTERED ([YearCode] ASC),
    CONSTRAINT [CK_mst_AcademicYears_DateRange] CHECK ([EndDate] > [StartDate]),
    CONSTRAINT [CK_mst_AcademicYears_LifecycleState] CHECK ([LifecycleState] IN (N'Draft', N'AdmissionsOpen', N'AcademicActive', N'Closing', N'Archived'))
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [IX_mst_AcademicYears_SingleDefault]
    ON [mst].[AcademicYears] ([IsCurrentDefault])
    WHERE ([IsCurrentDefault] = 1);
GO
