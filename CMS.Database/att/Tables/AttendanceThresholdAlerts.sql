-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Tracks low-attendance alerts (<75%) with 168-hour cooldown hysteresis per student per subject (FR-ATT-04).

CREATE TABLE [att].[AttendanceThresholdAlerts]
(
    [AlertId]          BIGINT        IDENTITY(1, 1) NOT NULL,
    [AcademicYearId]   BIGINT        NOT NULL,
    [StudentId]        BIGINT        NOT NULL,
    [CourseId]         BIGINT        NOT NULL,
    [CurrentPercent]   DECIMAL(5, 2) NOT NULL,
    [ThresholdPercent] DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_att_Alerts_Threshold] DEFAULT (75.00),
    [Channel]          NVARCHAR(16)  NOT NULL,
    [Recipient]        NVARCHAR(256) NOT NULL,
    [OutboxJobId]      BIGINT        NULL,
    [AlertSentAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_att_Alerts_SentAt] DEFAULT (SYSUTCDATETIME()),
    [CooldownUntilUtc] DATETIME2(3)  NOT NULL,
    CONSTRAINT [PK_att_AttendanceThresholdAlerts] PRIMARY KEY CLUSTERED ([AlertId] ASC),
    CONSTRAINT [FK_att_Alerts_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_att_Alerts_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId])
);
GO

CREATE NONCLUSTERED INDEX [IX_att_Alerts_CooldownLookup]
    ON [att].[AttendanceThresholdAlerts] ([AcademicYearId] ASC, [StudentId] ASC, [CourseId] ASC, [CooldownUntilUtc] DESC);
GO
