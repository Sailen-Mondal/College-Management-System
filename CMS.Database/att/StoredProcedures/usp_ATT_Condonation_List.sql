-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists attendance condonation requests filtered by academic year, status, or student (FR-ATT-05).

CREATE PROCEDURE [att].[usp_ATT_Condonation_List]
    @AcademicYearId BIGINT       = NULL,
    @Status         NVARCHAR(24) = NULL,
    @StudentId      BIGINT       = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        cr.[CondonationRequestId],
        cr.[AcademicYearId],
        cr.[SemesterNumber],
        cr.[StudentId],
        cr.[EnrolmentNo],
        cr.[StudentName],
        cr.[CourseId],
        c.[CourseCode],
        cr.[CurrentPercent],
        cr.[Reason],
        cr.[Status],
        cr.[ReviewedByUserId],
        cr.[ReviewerRemarks],
        cr.[CreatedAtUtc],
        cr.[ReviewedAtUtc]
    FROM [att].[CondonationRequests] AS cr
    LEFT JOIN [mst].[Courses] AS c ON c.[CourseId] = cr.[CourseId]
    WHERE (@AcademicYearId IS NULL OR cr.[AcademicYearId] = @AcademicYearId)
      AND (@Status IS NULL OR cr.[Status] = @Status)
      AND (@StudentId IS NULL OR cr.[StudentId] = @StudentId)
    ORDER BY cr.[CreatedAtUtc] DESC, cr.[CondonationRequestId] DESC;
END;
GO
