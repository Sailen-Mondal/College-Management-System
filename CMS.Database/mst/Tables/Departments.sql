-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Master table of academic and administrative departments (FR-MST-02).

CREATE TABLE [mst].[Departments]
(
    [DepartmentId]   BIGINT        IDENTITY(1, 1) NOT NULL,
    [DepartmentCode] NVARCHAR(32)  NOT NULL,
    [DepartmentName] NVARCHAR(150) NOT NULL,
    [ShortName]      NVARCHAR(32)  NULL,
    [IsAcademic]     BIT           NOT NULL CONSTRAINT [DF_mst_Departments_IsAcademic] DEFAULT (1),
    [IsActive]       BIT           NOT NULL CONSTRAINT [DF_mst_Departments_IsActive] DEFAULT (1),
    [CreatedAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Departments_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Departments_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_Departments] PRIMARY KEY CLUSTERED ([DepartmentId] ASC),
    CONSTRAINT [UQ_mst_Departments_Code] UNIQUE NONCLUSTERED ([DepartmentCode] ASC)
);
GO
