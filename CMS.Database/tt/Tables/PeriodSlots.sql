-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores academic timetable period slots, break windows, shifts, and active working days (FR-TT-01).

CREATE TABLE [tt].[PeriodSlots]
(
    [PeriodSlotId]   BIGINT       IDENTITY(1, 1) NOT NULL,
    [AcademicYearId] BIGINT       NULL,
    [SlotCode]       NVARCHAR(16) NOT NULL,
    [SlotName]       NVARCHAR(80) NOT NULL,
    [ShiftName]      NVARCHAR(32) NOT NULL CONSTRAINT [DF_tt_PeriodSlots_ShiftName] DEFAULT (N'Day'),
    [PeriodNumber]   INT          NOT NULL,
    [StartTime]      TIME(0)      NOT NULL,
    [EndTime]        TIME(0)      NOT NULL,
    [IsBreak]        BIT          NOT NULL CONSTRAINT [DF_tt_PeriodSlots_IsBreak] DEFAULT (0),
    [WorkingDaysCsv] NVARCHAR(32) NOT NULL CONSTRAINT [DF_tt_PeriodSlots_WorkingDays] DEFAULT (N'1,2,3,4,5,6'),
    [IsActive]       BIT          NOT NULL CONSTRAINT [DF_tt_PeriodSlots_IsActive] DEFAULT (1),
    [CreatedAtUtc]   DATETIME2(3) NOT NULL CONSTRAINT [DF_tt_PeriodSlots_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]   DATETIME2(3) NOT NULL CONSTRAINT [DF_tt_PeriodSlots_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_tt_PeriodSlots] PRIMARY KEY CLUSTERED ([PeriodSlotId] ASC),
    CONSTRAINT [FK_tt_PeriodSlots_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [CK_tt_PeriodSlots_PeriodNumber] CHECK ([PeriodNumber] >= 1 AND [PeriodNumber] <= 20),
    CONSTRAINT [CK_tt_PeriodSlots_TimeRange] CHECK ([EndTime] > [StartTime])
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_tt_PeriodSlots_GlobalCode]
    ON [tt].[PeriodSlots] ([SlotCode] ASC)
    WHERE ([AcademicYearId] IS NULL);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_tt_PeriodSlots_YearCode]
    ON [tt].[PeriodSlots] ([AcademicYearId] ASC, [SlotCode] ASC)
    WHERE ([AcademicYearId] IS NOT NULL);
GO

CREATE NONCLUSTERED INDEX [IX_tt_PeriodSlots_ActiveOrder]
    ON [tt].[PeriodSlots] ([IsActive] ASC, [ShiftName] ASC, [PeriodNumber] ASC)
    INCLUDE ([AcademicYearId], [SlotCode], [SlotName], [StartTime], [EndTime], [IsBreak], [WorkingDaysCsv]);
GO
