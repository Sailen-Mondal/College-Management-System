-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Records anonymous student feedback for a faculty subject allocation with one-way duplicate prevention (FR-FAC-06).

CREATE PROCEDURE [fac].[usp_FAC_Feedback_Submit]
    @FacultyId              BIGINT,
    @CourseId               BIGINT,
    @SectionId              BIGINT         = NULL,
    @AcademicYearId         BIGINT,
    @SemesterNumber         INT,
    @SubmissionHash         NVARCHAR(64),
    @TeachingClarityRating  TINYINT,
    @PunctualityRating      TINYINT,
    @SubjectKnowledgeRating TINYINT,
    @InteractionRating      TINYINT,
    @Comments               NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (
        SELECT 1
        FROM [fac].[SubjectAllocations]
        WHERE [FacultyId] = @FacultyId
          AND [CourseId] = @CourseId
          AND [AcademicYearId] = @AcademicYearId
          AND [SemesterNumber] = @SemesterNumber
          AND [IsActive] = 1
          AND (@SectionId IS NULL OR [SectionId] = @SectionId)
    )
    BEGIN
        THROW 50031, N'No active subject allocation exists for the specified faculty, course, and semester.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM [fac].[FacultyFeedback]
        WHERE [FacultyId] = @FacultyId
          AND [CourseId] = @CourseId
          AND [AcademicYearId] = @AcademicYearId
          AND [SemesterNumber] = @SemesterNumber
          AND [SubmissionHash] = @SubmissionHash
    )
    BEGIN
        THROW 50032, N'Feedback has already been submitted for this faculty and subject in the selected semester.', 1;
    END;

    DECLARE @OverallRating DECIMAL(3, 2) = CAST(
        (CAST(@TeachingClarityRating AS DECIMAL(5, 2))
         + CAST(@PunctualityRating AS DECIMAL(5, 2))
         + CAST(@SubjectKnowledgeRating AS DECIMAL(5, 2))
         + CAST(@InteractionRating AS DECIMAL(5, 2))) / 4.0
        AS DECIMAL(3, 2)
    );

    INSERT INTO [fac].[FacultyFeedback]
    (
        [FacultyId],
        [CourseId],
        [SectionId],
        [AcademicYearId],
        [SemesterNumber],
        [SubmissionHash],
        [TeachingClarityRating],
        [PunctualityRating],
        [SubjectKnowledgeRating],
        [InteractionRating],
        [OverallRating],
        [Comments],
        [SubmittedAtUtc]
    )
    VALUES
    (
        @FacultyId,
        @CourseId,
        @SectionId,
        @AcademicYearId,
        @SemesterNumber,
        @SubmissionHash,
        @TeachingClarityRating,
        @PunctualityRating,
        @SubjectKnowledgeRating,
        @InteractionRating,
        @OverallRating,
        @Comments,
        SYSUTCDATETIME()
    );

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [FeedbackId];
END;
GO
