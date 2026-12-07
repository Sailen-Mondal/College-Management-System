-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores processed course-wise grades and overall CBCS SGPA/CGPA semester results (FR-EXM-06, FR-EXM-07).

CREATE TABLE [exam].[StudentCourseResults]
(
    [CourseResultId]     BIGINT        IDENTITY(1, 1) NOT NULL,
    [ExamCycleId]        BIGINT        NOT NULL,
    [StudentId]          BIGINT        NOT NULL,
    [CourseId]           BIGINT        NOT NULL,
    [CourseCode]         NVARCHAR(24)  NOT NULL,
    [CourseTitle]        NVARCHAR(150) NOT NULL,
    [Credits]            DECIMAL(4, 1) NOT NULL,
    [TotalWeightedMarks] DECIMAL(6, 2) NOT NULL,
    [GradeLetter]        NVARCHAR(8)   NOT NULL,
    [GradePoint]         DECIMAL(4, 2) NOT NULL,
    [IsPass]             BIT           NOT NULL,
    [IsBacklog]          BIT           NOT NULL,
    [IsUfmHold]          BIT           NOT NULL,
    CONSTRAINT [PK_exam_StudentCourseResults] PRIMARY KEY CLUSTERED ([CourseResultId] ASC),
    CONSTRAINT [UQ_exam_CourseResults_Key] UNIQUE ([ExamCycleId], [StudentId], [CourseId]),
    CONSTRAINT [FK_exam_CourseResults_Cycle] FOREIGN KEY ([ExamCycleId]) REFERENCES [exam].[ExamCycles] ([ExamCycleId]),
    CONSTRAINT [FK_exam_CourseResults_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId])
);
GO

CREATE TABLE [exam].[StudentSemesterResults]
(
    [SemesterResultId]       BIGINT        IDENTITY(1, 1) NOT NULL,
    [ExamCycleId]            BIGINT        NOT NULL,
    [AcademicYearId]         BIGINT        NOT NULL,
    [SemesterNumber]         INT           NOT NULL,
    [StudentId]              BIGINT        NOT NULL,
    [EnrolmentNo]            NVARCHAR(32)  NOT NULL,
    [StudentName]            NVARCHAR(150) NOT NULL,
    [TotalCreditsRegistered] DECIMAL(6, 1) NOT NULL,
    [TotalCreditsEarned]     DECIMAL(6, 1) NOT NULL,
    [Sgpa]                   DECIMAL(4, 2) NOT NULL,
    [Cgpa]                   DECIMAL(4, 2) NOT NULL,
    [BacklogCount]           INT           NOT NULL,
    [ResultStatus]           NVARCHAR(24)  NOT NULL,
    [IsPublished]            BIT           NOT NULL CONSTRAINT [DF_exam_SemResults_Published] DEFAULT (0),
    [PublishedAtUtc]         DATETIME2(3)  NULL,
    CONSTRAINT [PK_exam_StudentSemesterResults] PRIMARY KEY CLUSTERED ([SemesterResultId] ASC),
    CONSTRAINT [UQ_exam_SemResults_Key] UNIQUE ([ExamCycleId], [StudentId]),
    CONSTRAINT [FK_exam_SemResults_Cycle] FOREIGN KEY ([ExamCycleId]) REFERENCES [exam].[ExamCycles] ([ExamCycleId]),
    CONSTRAINT [FK_exam_SemResults_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId]),
    CONSTRAINT [CK_exam_SemResults_Status] CHECK ([ResultStatus] IN (N'Pass', N'Backlog', N'Withheld'))
);
GO
