-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores anonymous student feedback per faculty and subject using one-way duplicate prevention hashes (FR-FAC-06).

CREATE TABLE [fac].[FacultyFeedback]
(
    [FeedbackId]             BIGINT         IDENTITY(1, 1) NOT NULL,
    [FacultyId]              BIGINT         NOT NULL,
    [CourseId]               BIGINT         NOT NULL,
    [SectionId]              BIGINT         NULL,
    [AcademicYearId]         BIGINT         NOT NULL,
    [SemesterNumber]         INT            NOT NULL,
    [SubmissionHash]         NVARCHAR(64)   NOT NULL,
    [TeachingClarityRating]  TINYINT        NOT NULL,
    [PunctualityRating]      TINYINT        NOT NULL,
    [SubjectKnowledgeRating] TINYINT        NOT NULL,
    [InteractionRating]      TINYINT        NOT NULL,
    [OverallRating]          DECIMAL(3, 2)  NOT NULL,
    [Comments]               NVARCHAR(1000) NULL,
    [SubmittedAtUtc]         DATETIME2(3)   NOT NULL CONSTRAINT [DF_fac_FacultyFeedback_SubmittedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fac_FacultyFeedback] PRIMARY KEY CLUSTERED ([FeedbackId] ASC),
    CONSTRAINT [FK_fac_FacultyFeedback_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_fac_FacultyFeedback_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId]),
    CONSTRAINT [FK_fac_FacultyFeedback_Section] FOREIGN KEY ([SectionId]) REFERENCES [mst].[Sections] ([SectionId]),
    CONSTRAINT [FK_fac_FacultyFeedback_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [UQ_fac_FacultyFeedback_AnonSubmission] UNIQUE NONCLUSTERED ([FacultyId] ASC, [CourseId] ASC, [AcademicYearId] ASC, [SemesterNumber] ASC, [SubmissionHash] ASC),
    CONSTRAINT [CK_fac_FacultyFeedback_Semester] CHECK ([SemesterNumber] >= 1 AND [SemesterNumber] <= 12),
    CONSTRAINT [CK_fac_FacultyFeedback_Ratings] CHECK (
        [TeachingClarityRating] BETWEEN 1 AND 5
        AND [PunctualityRating] BETWEEN 1 AND 5
        AND [SubjectKnowledgeRating] BETWEEN 1 AND 5
        AND [InteractionRating] BETWEEN 1 AND 5
    )
);
GO

CREATE NONCLUSTERED INDEX [IX_fac_FacultyFeedback_FacultyYear]
    ON [fac].[FacultyFeedback] ([FacultyId] ASC, [AcademicYearId] ASC, [CourseId] ASC)
    INCLUDE ([OverallRating], [TeachingClarityRating], [PunctualityRating], [SubjectKnowledgeRating], [InteractionRating]);
GO
