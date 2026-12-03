-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores weekly class timetable entries supporting Lab Batch A/B/C splits and open-elective cohorts (FR-TT-02, FR-TT-03).

CREATE TABLE [tt].[TimetableEntries]
(
    [TimetableEntryId]  BIGINT        IDENTITY(1, 1) NOT NULL,
    [AcademicYearId]    BIGINT        NOT NULL,
    [SemesterId]        BIGINT        NULL,
    [SemesterNumber]    INT           NOT NULL,
    [SectionId]         BIGINT        NOT NULL,
    [CourseId]          BIGINT        NOT NULL,
    [FacultyId]         BIGINT        NOT NULL,
    [RoomId]            BIGINT        NOT NULL,
    [PeriodSlotId]      BIGINT        NOT NULL,
    [DayOfWeek]         TINYINT       NOT NULL,
    [SessionType]       NVARCHAR(24)  NOT NULL CONSTRAINT [DF_tt_TimetableEntries_SessionType] DEFAULT (N'Theory'),
    [LabBatchCode]      NVARCHAR(16)  NOT NULL CONSTRAINT [DF_tt_TimetableEntries_LabBatch] DEFAULT (N'ALL'),
    [ElectiveGroupCode] NVARCHAR(32)  NULL,
    [EffectiveFrom]     DATE          NULL,
    [EffectiveTo]       DATE          NULL,
    [Remarks]           NVARCHAR(300) NULL,
    [IsActive]          BIT           NOT NULL CONSTRAINT [DF_tt_TimetableEntries_IsActive] DEFAULT (1),
    [CreatedByUserId]   BIGINT        NULL,
    [CreatedAtUtc]      DATETIME2(3)  NOT NULL CONSTRAINT [DF_tt_TimetableEntries_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]      DATETIME2(3)  NOT NULL CONSTRAINT [DF_tt_TimetableEntries_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_tt_TimetableEntries] PRIMARY KEY CLUSTERED ([TimetableEntryId] ASC),
    CONSTRAINT [FK_tt_TimetableEntries_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_tt_TimetableEntries_Semester] FOREIGN KEY ([SemesterId]) REFERENCES [mst].[Semesters] ([SemesterId]),
    CONSTRAINT [FK_tt_TimetableEntries_Section] FOREIGN KEY ([SectionId]) REFERENCES [mst].[Sections] ([SectionId]),
    CONSTRAINT [FK_tt_TimetableEntries_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId]),
    CONSTRAINT [FK_tt_TimetableEntries_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_tt_TimetableEntries_Room] FOREIGN KEY ([RoomId]) REFERENCES [tt].[Rooms] ([RoomId]),
    CONSTRAINT [FK_tt_TimetableEntries_PeriodSlot] FOREIGN KEY ([PeriodSlotId]) REFERENCES [tt].[PeriodSlots] ([PeriodSlotId]),
    CONSTRAINT [CK_tt_TimetableEntries_Semester] CHECK ([SemesterNumber] >= 1 AND [SemesterNumber] <= 12),
    CONSTRAINT [CK_tt_TimetableEntries_DayOfWeek] CHECK ([DayOfWeek] >= 1 AND [DayOfWeek] <= 7),
    CONSTRAINT [CK_tt_TimetableEntries_SessionType] CHECK ([SessionType] IN (N'Theory', N'Lab', N'Tutorial', N'Elective', N'Project')),
    CONSTRAINT [CK_tt_TimetableEntries_LabBatch] CHECK ([LabBatchCode] IN (N'ALL', N'A', N'B', N'C')),
    CONSTRAINT [CK_tt_TimetableEntries_EffectiveDates] CHECK ([EffectiveTo] IS NULL OR [EffectiveFrom] IS NULL OR [EffectiveTo] >= [EffectiveFrom])
);
GO

CREATE NONCLUSTERED INDEX [IX_tt_TimetableEntries_ClashLookup]
    ON [tt].[TimetableEntries] ([AcademicYearId] ASC, [SemesterNumber] ASC, [DayOfWeek] ASC, [IsActive] ASC)
    INCLUDE ([PeriodSlotId], [FacultyId], [RoomId], [SectionId], [LabBatchCode], [ElectiveGroupCode], [EffectiveFrom], [EffectiveTo]);
GO

CREATE NONCLUSTERED INDEX [IX_tt_TimetableEntries_SectionView]
    ON [tt].[TimetableEntries] ([SectionId] ASC, [AcademicYearId] ASC, [SemesterNumber] ASC, [IsActive] ASC)
    INCLUDE ([DayOfWeek], [PeriodSlotId], [CourseId], [FacultyId], [RoomId], [LabBatchCode], [ElectiveGroupCode]);
GO

CREATE NONCLUSTERED INDEX [IX_tt_TimetableEntries_FacultyView]
    ON [tt].[TimetableEntries] ([FacultyId] ASC, [AcademicYearId] ASC, [SemesterNumber] ASC, [IsActive] ASC)
    INCLUDE ([DayOfWeek], [PeriodSlotId], [SectionId], [CourseId], [RoomId], [LabBatchCode]);
GO
