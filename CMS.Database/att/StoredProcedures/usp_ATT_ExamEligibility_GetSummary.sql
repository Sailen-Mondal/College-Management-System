-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Sprint 3 contract returning exam eligibility (>=75% Eligible, 65-74.99% Condonation, <65% Detained).

CREATE PROCEDURE [att].[usp_ATT_ExamEligibility_GetSummary]
    @AcademicYearId BIGINT,
    @SemesterNumber INT    = NULL,
    @SectionId      BIGINT = NULL,
    @StudentId      BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH [StudentOverall] AS
    (
        SELECT
            s.[AcademicYearId],
            s.[SemesterNumber],
            s.[SectionId],
            r.[StudentId],
            MAX(r.[EnrolmentNo]) AS [EnrolmentNo],
            MAX(r.[StudentName]) AS [StudentName],
            COUNT(*) AS [TotalClasses],
            SUM(CASE WHEN r.[Status] IN (N'P', N'O') THEN 1 ELSE 0 END) AS [AttendedClasses],
            CAST(
                ROUND(
                    SUM(CASE WHEN r.[Status] IN (N'P', N'O') THEN 1.0 ELSE 0.0 END) * 100.0
                    / NULLIF(COUNT(*), 0),
                    2
                ) AS DECIMAL(5, 2)
            ) AS [OverallPercent]
        FROM [att].[AttendanceRecords] AS r
        INNER JOIN [att].[AttendanceSessions] AS s ON s.[SessionId] = r.[SessionId]
        WHERE s.[AcademicYearId] = @AcademicYearId
          AND (@SemesterNumber IS NULL OR s.[SemesterNumber] = @SemesterNumber)
          AND (@SectionId IS NULL OR s.[SectionId] = @SectionId)
          AND (@StudentId IS NULL OR r.[StudentId] = @StudentId)
        GROUP BY s.[AcademicYearId], s.[SemesterNumber], s.[SectionId], r.[StudentId]
    )
    SELECT
        so.[AcademicYearId],
        so.[SemesterNumber],
        so.[SectionId],
        so.[StudentId],
        so.[EnrolmentNo],
        so.[StudentName],
        so.[TotalClasses],
        so.[AttendedClasses],
        so.[OverallPercent],
        CAST(CASE WHEN EXISTS (
            SELECT 1
            FROM [att].[CondonationRequests] AS cr
            WHERE cr.[AcademicYearId] = so.[AcademicYearId]
              AND cr.[SemesterNumber] = so.[SemesterNumber]
              AND cr.[StudentId] = so.[StudentId]
              AND cr.[Status] = N'Approved'
        ) THEN 1 ELSE 0 END AS BIT) AS [HasApprovedCondonation],
        CASE
            WHEN so.[OverallPercent] >= 75.00 THEN N'Eligible'
            WHEN so.[OverallPercent] >= 65.00 AND EXISTS (
                SELECT 1
                FROM [att].[CondonationRequests] AS cr
                WHERE cr.[AcademicYearId] = so.[AcademicYearId]
                  AND cr.[SemesterNumber] = so.[SemesterNumber]
                  AND cr.[StudentId] = so.[StudentId]
                  AND cr.[Status] = N'Approved'
            ) THEN N'CondonationApproved'
            WHEN so.[OverallPercent] >= 65.00 THEN N'Condonation'
            ELSE N'Detained'
        END AS [EligibilityStatus]
    FROM [StudentOverall] AS so
    ORDER BY so.[OverallPercent] ASC, so.[EnrolmentNo] ASC;
END;
GO
