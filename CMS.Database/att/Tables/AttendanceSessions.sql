-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Timetable-linked period attendance capture header with configurable edit lock and HOD override audit (FR-ATT-01, FR-ATT-02).

CREATE TABLE [att].[AttendanceSessions]
(
    [SessionId]                BIGINT        IDENTITY(1, 1) NOT NULL,
    [TimetableEntryId]         BIGINT        NOT NULL,
    [AcademicYearId]           BIGINT        NOT NULL,
    [SemesterNumber]           INT           NOT NULL,
    [SectionId]                BIGINT        NOT NULL,
    [CourseId]                 BIGINT        NOT NULL,
    [FacultyId]                BIGINT        NOT NULL,
    [PeriodSlotId]             BIGINT        NOT NULL,
    [AttendanceDate]           DATE          NOT NULL,
    [EditWindowExpiresAtUtc]   DATETIME2(3)  NOT NULL,
    [IsLocked]                 BIT           NOT NULL CONSTRAINT [DF_att_AttendanceSessions_IsLocked] DEFAULT (0),
    [OverrideReason]           NVARCHAR(300) NULL,
    [OverrideApprovedByUserId] BIGINT        NULL,
    [OverrideApprovedAtUtc]    DATETIME2(3)  NULL,
    [CreatedByUserId]          BIGINT        NULL,
    [CreatedAtUtc]             DATETIME2(3)  NOT NULL CONSTRAINT [DF_att_AttendanceSessions_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]             DATETIME2(3)  NOT NULL CONSTRAINT [DF_att_AttendanceSessions_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_att_AttendanceSessions] PRIMARY KEY CLUSTERED ([SessionId] ASC),
    CONSTRAINT [FK_att_AttendanceSessions_TimetableEntry] FOREIGN KEY ([TimetableEntryId]) REFERENCES [tt].[TimetableEntries] ([TimetableEntryId]),
    CONSTRAINT [FK_att_AttendanceSessions_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_att_AttendanceSessions_Section] FOREIGN KEY ([SectionId]) REFERENCES [mst].[Sections] ([SectionId]),
    CONSTRAINT [FK_att_AttendanceSessions_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId]),
    CONSTRAINT [FK_att_AttendanceSessions_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_att_AttendanceSessions_PeriodSlot] FOREIGN KEY ([PeriodSlotId]) REFERENCES [tt].[PeriodSlots] ([PeriodSlotId]),
    CONSTRAINT [UQ_att_AttendanceSessions_EntryDate] UNIQUE NONCLUSTERED ([TimetableEntryId] ASC, [AttendanceDate] ASC)
);
GO

CREATE NONCLUSTERED INDEX [IX_att_AttendanceSessions_Lookup]
    ON [att].[AttendanceSessions] ([AcademicYearId] ASC, [SectionId] ASC, [CourseId] ASC, [AttendanceDate] DESC);
GO
