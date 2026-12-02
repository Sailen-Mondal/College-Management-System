-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Defines semesters or academic terms scoped to an academic year (FR-MST-01).

CREATE TABLE [mst].[Semesters]
(
    [SemesterId]     BIGINT       IDENTITY(1, 1) NOT NULL,
    [AcademicYearId] BIGINT       NOT NULL,
    [SemesterNumber] INT          NOT NULL,
    [SemesterName]   NVARCHAR(64) NOT NULL,
    [StartDate]      DATE         NOT NULL,
    [EndDate]        DATE         NOT NULL,
    [IsActive]       BIT          NOT NULL CONSTRAINT [DF_mst_Semesters_IsActive] DEFAULT (1),
    [CreatedAtUtc]   DATETIME2(3) NOT NULL CONSTRAINT [DF_mst_Semesters_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_Semesters] PRIMARY KEY CLUSTERED ([SemesterId] ASC),
    CONSTRAINT [FK_mst_Semesters_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [UQ_mst_Semesters_YearNumber] UNIQUE NONCLUSTERED ([AcademicYearId] ASC, [SemesterNumber] ASC),
    CONSTRAINT [CK_mst_Semesters_Number] CHECK ([SemesterNumber] >= 1 AND [SemesterNumber] <= 12),
    CONSTRAINT [CK_mst_Semesters_DateRange] CHECK ([EndDate] > [StartDate])
);
GO
