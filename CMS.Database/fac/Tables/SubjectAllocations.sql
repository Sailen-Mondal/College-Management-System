-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores HOD subject allocations assigning faculty to courses per section, semester, and academic year (FR-FAC-02, FR-FAC-04).

CREATE TABLE [fac].[SubjectAllocations]
(
    [SubjectAllocationId] BIGINT        IDENTITY(1, 1) NOT NULL,
    [FacultyId]           BIGINT        NOT NULL,
    [CourseId]            BIGINT        NOT NULL,
    [SectionId]           BIGINT        NOT NULL,
    [AcademicYearId]      BIGINT        NOT NULL,
    [SemesterId]          BIGINT        NULL,
    [SemesterNumber]      INT           NOT NULL,
    [RoleType]            NVARCHAR(24)  NOT NULL CONSTRAINT [DF_fac_SubjectAllocations_RoleType] DEFAULT (N'Primary'),
    [WeeklyHours]         DECIMAL(4, 1) NOT NULL,
    [AllocatedByUserId]   BIGINT        NULL,
    [Remarks]             NVARCHAR(300) NULL,
    [IsActive]            BIT           NOT NULL CONSTRAINT [DF_fac_SubjectAllocations_IsActive] DEFAULT (1),
    [CreatedAtUtc]        DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_SubjectAllocations_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]        DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_SubjectAllocations_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fac_SubjectAllocations] PRIMARY KEY CLUSTERED ([SubjectAllocationId] ASC),
    CONSTRAINT [FK_fac_SubjectAllocations_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_fac_SubjectAllocations_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId]),
    CONSTRAINT [FK_fac_SubjectAllocations_Section] FOREIGN KEY ([SectionId]) REFERENCES [mst].[Sections] ([SectionId]),
    CONSTRAINT [FK_fac_SubjectAllocations_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_fac_SubjectAllocations_Semester] FOREIGN KEY ([SemesterId]) REFERENCES [mst].[Semesters] ([SemesterId]),
    CONSTRAINT [UQ_fac_SubjectAllocations_Key] UNIQUE NONCLUSTERED ([FacultyId] ASC, [CourseId] ASC, [SectionId] ASC, [AcademicYearId] ASC, [SemesterNumber] ASC),
    CONSTRAINT [CK_fac_SubjectAllocations_Semester] CHECK ([SemesterNumber] >= 1 AND [SemesterNumber] <= 12),
    CONSTRAINT [CK_fac_SubjectAllocations_RoleType] CHECK ([RoleType] IN (N'Primary', N'CoFaculty', N'LabAssistant')),
    CONSTRAINT [CK_fac_SubjectAllocations_WeeklyHours] CHECK ([WeeklyHours] > 0 AND [WeeklyHours] <= 40)
);
GO

CREATE NONCLUSTERED INDEX [IX_fac_SubjectAllocations_YearFaculty]
    ON [fac].[SubjectAllocations] ([AcademicYearId] ASC, [FacultyId] ASC, [IsActive] ASC)
    INCLUDE ([CourseId], [SectionId], [SemesterNumber], [WeeklyHours], [RoleType]);
GO

CREATE NONCLUSTERED INDEX [IX_fac_SubjectAllocations_SectionCourse]
    ON [fac].[SubjectAllocations] ([SectionId] ASC, [CourseId] ASC, [AcademicYearId] ASC)
    WHERE ([IsActive] = 1);
GO
