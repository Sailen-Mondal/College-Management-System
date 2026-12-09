-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Computes per-student per-subject attendance percentages and shortage flags (FR-ATT-03, FR-ATT-04).

CREATE PROCEDURE [att].[usp_ATT_StudentPercentage_List]
    @AcademicYearId BIGINT = NULL,
    @SectionId      BIGINT = NULL,
    @CourseId       BIGINT = NULL,
    @StudentId      BIGINT = NULL,
    @BelowPercent   DECIMAL(5, 2) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH [SubjectStats] AS
    (
        SELECT
            s.[AcademicYearId],
            s.[SemesterNumber],
            s.[SectionId],
            sec.[SectionCode],
            p.[ProgramCode],
            s.[CourseId],
            c.[CourseCode],
            c.[CourseTitle],
            r.[StudentId],
            MAX(r.[EnrolmentNo]) AS [EnrolmentNo],
            MAX(r.[StudentName]) AS [StudentName],
            MAX(COALESCE(sr.[StudentEmail], NULLIF(LTRIM(RTRIM(stu.[Email])), N''))) AS [StudentEmail],
            MAX(COALESCE(sr.[ParentMobile], NULLIF(LTRIM(RTRIM(stu.[GuardianMobile])), N''), NULLIF(LTRIM(RTRIM(stu.[Mobile])), N''))) AS [ParentMobile],
            COUNT_BIG(*) AS [TotalClasses],
            SUM(CASE WHEN r.[Status] = N'P' THEN 1 ELSE 0 END) AS [PresentCount],
            SUM(CASE WHEN r.[Status] = N'A' THEN 1 ELSE 0 END) AS [AbsentCount],
            SUM(CASE WHEN r.[Status] = N'L' THEN 1 ELSE 0 END) AS [LeaveCount],
            SUM(CASE WHEN r.[Status] = N'O' THEN 1 ELSE 0 END) AS [OdCount],
            CAST(
                ROUND(
                    SUM(CASE WHEN r.[Status] IN (N'P', N'O') THEN 1.0 ELSE 0.0 END) * 100.0
                    / NULLIF(COUNT_BIG(*), 0),
                    2
                ) AS DECIMAL(5, 2)
            ) AS [AttendancePercent]
        FROM [att].[AttendanceRecords] AS r
        INNER JOIN [att].[AttendanceSessions] AS s ON s.[SessionId] = r.[SessionId]
        INNER JOIN [mst].[Sections] AS sec ON sec.[SectionId] = s.[SectionId]
        INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = sec.[ProgramId]
        INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = s.[CourseId]
        LEFT JOIN [sis].[Students] AS stu ON stu.[StudentId] = r.[StudentId]
        LEFT JOIN [att].[StudentRosters] AS sr
            ON sr.[StudentId] = r.[StudentId]
           AND sr.[SectionId] = s.[SectionId]
           AND sr.[AcademicYearId] = s.[AcademicYearId]
        WHERE (@AcademicYearId IS NULL OR s.[AcademicYearId] = @AcademicYearId)
          AND (@SectionId IS NULL OR s.[SectionId] = @SectionId)
          AND (@CourseId IS NULL OR s.[CourseId] = @CourseId)
          AND (@StudentId IS NULL OR r.[StudentId] = @StudentId)
        GROUP BY
            s.[AcademicYearId], s.[SemesterNumber], s.[SectionId], sec.[SectionCode], p.[ProgramCode],
            s.[CourseId], c.[CourseCode], c.[CourseTitle], r.[StudentId]
    )
    SELECT
        [AcademicYearId],
        [SemesterNumber],
        [SectionId],
        [SectionCode],
        [ProgramCode],
        [CourseId],
        [CourseCode],
        [CourseTitle],
        [StudentId],
        [EnrolmentNo],
        [StudentName],
        [StudentEmail],
        [ParentMobile],
        CAST([TotalClasses] AS INT) AS [TotalClasses],
        [PresentCount],
        [AbsentCount],
        [LeaveCount],
        [OdCount],
        [AttendancePercent]
    FROM [SubjectStats]
    WHERE (@BelowPercent IS NULL OR [AttendancePercent] < @BelowPercent)
    ORDER BY [AttendancePercent] ASC, [EnrolmentNo] ASC, [CourseCode] ASC;
END;
GO
