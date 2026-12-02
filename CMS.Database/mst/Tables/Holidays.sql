-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Academic holidays calendar scoped by academic year (FR-MST-04).

CREATE TABLE [mst].[Holidays]
(
    [HolidayId]      BIGINT        IDENTITY(1, 1) NOT NULL,
    [AcademicYearId] BIGINT        NOT NULL,
    [HolidayDate]    DATE          NOT NULL,
    [HolidayName]    NVARCHAR(150) NOT NULL,
    [HolidayType]    NVARCHAR(32)  NOT NULL,
    [IsActive]       BIT           NOT NULL CONSTRAINT [DF_mst_Holidays_IsActive] DEFAULT (1),
    [CreatedAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Holidays_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_Holidays] PRIMARY KEY CLUSTERED ([HolidayId] ASC),
    CONSTRAINT [FK_mst_Holidays_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [UQ_mst_Holidays_YearDate] UNIQUE NONCLUSTERED ([AcademicYearId] ASC, [HolidayDate] ASC),
    CONSTRAINT [CK_mst_Holidays_Type] CHECK ([HolidayType] IN (N'National', N'State', N'Institutional', N'ExamBreak'))
);
GO
