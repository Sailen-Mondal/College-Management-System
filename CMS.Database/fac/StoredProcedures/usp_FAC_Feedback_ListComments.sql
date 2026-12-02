-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists anonymized written student feedback comments without exposing any student identifier (FR-FAC-06).

CREATE PROCEDURE [fac].[usp_FAC_Feedback_ListComments]
    @FacultyId      BIGINT,
    @CourseId       BIGINT = NULL,
    @AcademicYearId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ff.[FeedbackId],
        ff.[FacultyId],
        ff.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        ff.[SemesterNumber],
        ff.[OverallRating],
        ff.[Comments],
        ff.[SubmittedAtUtc]
    FROM [fac].[FacultyFeedback] AS ff
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = ff.[CourseId]
    WHERE ff.[FacultyId] = @FacultyId
      AND (@CourseId IS NULL OR ff.[CourseId] = @CourseId)
      AND (@AcademicYearId IS NULL OR ff.[AcademicYearId] = @AcademicYearId)
      AND ff.[Comments] IS NOT NULL
      AND LTRIM(RTRIM(ff.[Comments])) <> N''
    ORDER BY ff.[SubmittedAtUtc] DESC, ff.[FeedbackId] DESC;
END;
GO
