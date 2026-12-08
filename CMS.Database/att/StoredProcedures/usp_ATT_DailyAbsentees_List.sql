-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists daily absent students across captured periods filtered by date, section, or course (FR-ATT-05).

CREATE PROCEDURE [att].[usp_ATT_DailyAbsentees_List]
    @AttendanceDate DATE,
    @AcademicYearId BIGINT = NULL,
    @SectionId      BIGINT = NULL,
    @CourseId       BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.[SessionId],
        s.[AttendanceDate],
        s.[SectionId],
        sec.[SectionCode],
        p.[ProgramCode],
        s.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        ps.[SlotCode],
        r.[StudentId],
        r.[EnrolmentNo],
        r.[StudentName],
        r.[Status],
        r.[Remarks],
        COALESCE(sr.[ParentMobile], NULLIF(LTRIM(RTRIM(stu.[GuardianMobile])), N''), NULLIF(LTRIM(RTRIM(stu.[Mobile])), N'')) AS [ParentMobile]
    FROM [att].[AttendanceRecords] AS r
    INNER JOIN [att].[AttendanceSessions] AS s ON s.[SessionId] = r.[SessionId]
    INNER JOIN [mst].[Sections] AS sec ON sec.[SectionId] = s.[SectionId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = sec.[ProgramId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = s.[CourseId]
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = s.[PeriodSlotId]
    LEFT JOIN [sis].[Students] AS stu ON stu.[StudentId] = r.[StudentId]
    LEFT JOIN [att].[StudentRosters] AS sr
        ON sr.[StudentId] = r.[StudentId]
       AND sr.[SectionId] = s.[SectionId]
       AND sr.[AcademicYearId] = s.[AcademicYearId]
    WHERE s.[AttendanceDate] = @AttendanceDate
      AND r.[Status] = N'A'
      AND (@AcademicYearId IS NULL OR s.[AcademicYearId] = @AcademicYearId)
      AND (@SectionId IS NULL OR s.[SectionId] = @SectionId)
      AND (@CourseId IS NULL OR s.[CourseId] = @CourseId)
    ORDER BY p.[ProgramCode] ASC, sec.[SectionCode] ASC, ps.[PeriodNumber] ASC, r.[EnrolmentNo] ASC;
END;
GO
