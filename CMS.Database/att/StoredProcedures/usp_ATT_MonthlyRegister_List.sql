-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Generates monthly attendance register aggregate per student and subject (FR-ATT-05).

CREATE PROCEDURE [att].[usp_ATT_MonthlyRegister_List]
    @AcademicYearId BIGINT,
    @YearNumber     INT,
    @MonthNumber    INT,
    @SectionId      BIGINT = NULL,
    @CourseId       BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.[AcademicYearId],
        s.[SectionId],
        sec.[SectionCode],
        s.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        r.[StudentId],
        MAX(r.[EnrolmentNo]) AS [EnrolmentNo],
        MAX(r.[StudentName]) AS [StudentName],
        COUNT(*) AS [TotalClasses],
        SUM(CASE WHEN r.[Status] = N'P' THEN 1 ELSE 0 END) AS [PresentCount],
        SUM(CASE WHEN r.[Status] = N'A' THEN 1 ELSE 0 END) AS [AbsentCount],
        SUM(CASE WHEN r.[Status] = N'L' THEN 1 ELSE 0 END) AS [LeaveCount],
        SUM(CASE WHEN r.[Status] = N'O' THEN 1 ELSE 0 END) AS [OdCount],
        CAST(
            ROUND(
                SUM(CASE WHEN r.[Status] IN (N'P', N'O') THEN 1.0 ELSE 0.0 END) * 100.0
                / NULLIF(COUNT(*), 0),
                2
            ) AS DECIMAL(5, 2)
        ) AS [AttendancePercent]
    FROM [att].[AttendanceRecords] AS r
    INNER JOIN [att].[AttendanceSessions] AS s ON s.[SessionId] = r.[SessionId]
    INNER JOIN [mst].[Sections] AS sec ON sec.[SectionId] = s.[SectionId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = s.[CourseId]
    WHERE s.[AcademicYearId] = @AcademicYearId
      AND YEAR(s.[AttendanceDate]) = @YearNumber
      AND MONTH(s.[AttendanceDate]) = @MonthNumber
      AND (@SectionId IS NULL OR s.[SectionId] = @SectionId)
      AND (@CourseId IS NULL OR s.[CourseId] = @CourseId)
    GROUP BY
        s.[AcademicYearId], s.[SectionId], sec.[SectionCode],
        s.[CourseId], c.[CourseCode], c.[CourseTitle], r.[StudentId]
    ORDER BY c.[CourseCode] ASC, MAX(r.[EnrolmentNo]) ASC;
END;
GO
