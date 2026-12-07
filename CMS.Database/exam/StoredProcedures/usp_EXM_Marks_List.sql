-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists entered assessment marks filtered by cycle, type, course, or student (FR-EXM-04).

CREATE PROCEDURE [exam].[usp_EXM_Marks_List]
    @ExamCycleId BIGINT = NULL,
    @ExamTypeId  BIGINT = NULL,
    @CourseId    BIGINT = NULL,
    @StudentId   BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        m.[MarkId],
        m.[ExamCycleId],
        m.[ExamTypeId],
        et.[TypeCode],
        et.[WeightagePercent],
        m.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        c.[Credits],
        m.[StudentId],
        m.[EnrolmentNo],
        m.[StudentName],
        m.[MaxMarks],
        m.[MarksObtained],
        m.[IsAbsent],
        m.[IsUfmHold],
        m.[IsLocked],
        m.[SubmittedByFacultyId],
        m.[UpdatedAtUtc]
    FROM [exam].[ExamMarks] AS m
    INNER JOIN [exam].[ExamTypes] AS et ON et.[ExamTypeId] = m.[ExamTypeId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = m.[CourseId]
    WHERE (@ExamCycleId IS NULL OR m.[ExamCycleId] = @ExamCycleId)
      AND (@ExamTypeId IS NULL OR m.[ExamTypeId] = @ExamTypeId)
      AND (@CourseId IS NULL OR m.[CourseId] = @CourseId)
      AND (@StudentId IS NULL OR m.[StudentId] = @StudentId)
    ORDER BY c.[CourseCode] ASC, et.[TypeCode] ASC, m.[EnrolmentNo] ASC;
END;
GO
