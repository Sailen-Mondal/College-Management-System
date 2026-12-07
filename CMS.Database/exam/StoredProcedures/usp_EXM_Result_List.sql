-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists semester SGPA/CGPA results, course-wise grade rows, and publishes exam cycles (FR-EXM-07, FR-EXM-08).

CREATE PROCEDURE [exam].[usp_EXM_Result_List]
    @ExamCycleId   BIGINT = NULL,
    @StudentId     BIGINT = NULL,
    @PublishedOnly BIT    = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        sr.[SemesterResultId],
        sr.[ExamCycleId],
        ec.[CycleCode],
        ec.[CycleName],
        sr.[AcademicYearId],
        sr.[SemesterNumber],
        sr.[StudentId],
        sr.[EnrolmentNo],
        sr.[StudentName],
        sr.[TotalCreditsRegistered],
        sr.[TotalCreditsEarned],
        sr.[Sgpa],
        sr.[Cgpa],
        sr.[BacklogCount],
        sr.[ResultStatus],
        sr.[IsPublished],
        sr.[PublishedAtUtc]
    FROM [exam].[StudentSemesterResults] AS sr
    INNER JOIN [exam].[ExamCycles] AS ec ON ec.[ExamCycleId] = sr.[ExamCycleId]
    WHERE (@ExamCycleId IS NULL OR sr.[ExamCycleId] = @ExamCycleId)
      AND (@StudentId IS NULL OR sr.[StudentId] = @StudentId)
      AND (@PublishedOnly = 0 OR sr.[IsPublished] = 1)
    ORDER BY sr.[Sgpa] DESC, sr.[EnrolmentNo] ASC;
END;
GO
