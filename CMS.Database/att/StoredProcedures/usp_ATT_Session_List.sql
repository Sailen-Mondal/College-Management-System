-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists captured attendance sessions with course, section, faculty, and period details (FR-ATT-01, FR-ATT-02).

CREATE PROCEDURE [att].[usp_ATT_Session_List]
    @AcademicYearId BIGINT = NULL,
    @SectionId      BIGINT = NULL,
    @CourseId       BIGINT = NULL,
    @FacultyId      BIGINT = NULL,
    @FromDate       DATE   = NULL,
    @ToDate         DATE   = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.[SessionId],
        s.[TimetableEntryId],
        s.[AcademicYearId],
        s.[SemesterNumber],
        s.[SectionId],
        sec.[SectionCode],
        p.[ProgramCode],
        s.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        s.[FacultyId],
        f.[FullName] AS [FacultyName],
        f.[DepartmentId],
        s.[PeriodSlotId],
        ps.[SlotCode],
        ps.[SlotName],
        s.[AttendanceDate],
        s.[EditWindowExpiresAtUtc],
        s.[IsLocked],
        s.[OverrideReason],
        s.[OverrideApprovedByUserId],
        s.[OverrideApprovedAtUtc],
        s.[UpdatedAtUtc],
        ISNULL(SUM(CASE WHEN r.[Status] = N'P' THEN 1 ELSE 0 END), 0) AS [PresentCount],
        ISNULL(SUM(CASE WHEN r.[Status] = N'A' THEN 1 ELSE 0 END), 0) AS [AbsentCount],
        ISNULL(SUM(CASE WHEN r.[Status] = N'L' THEN 1 ELSE 0 END), 0) AS [LeaveCount],
        ISNULL(SUM(CASE WHEN r.[Status] = N'O' THEN 1 ELSE 0 END), 0) AS [OdCount]
    FROM [att].[AttendanceSessions] AS s
    INNER JOIN [mst].[Sections] AS sec ON sec.[SectionId] = s.[SectionId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = sec.[ProgramId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = s.[CourseId]
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = s.[FacultyId]
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = s.[PeriodSlotId]
    LEFT JOIN [att].[AttendanceRecords] AS r ON r.[SessionId] = s.[SessionId]
    WHERE (@AcademicYearId IS NULL OR s.[AcademicYearId] = @AcademicYearId)
      AND (@SectionId IS NULL OR s.[SectionId] = @SectionId)
      AND (@CourseId IS NULL OR s.[CourseId] = @CourseId)
      AND (@FacultyId IS NULL OR s.[FacultyId] = @FacultyId)
      AND (@FromDate IS NULL OR s.[AttendanceDate] >= @FromDate)
      AND (@ToDate IS NULL OR s.[AttendanceDate] <= @ToDate)
    GROUP BY
        s.[SessionId], s.[TimetableEntryId], s.[AcademicYearId], s.[SemesterNumber],
        s.[SectionId], sec.[SectionCode], p.[ProgramCode], s.[CourseId], c.[CourseCode], c.[CourseTitle],
        s.[FacultyId], f.[FullName], f.[DepartmentId], s.[PeriodSlotId], ps.[SlotCode], ps.[SlotName], ps.[PeriodNumber],
        s.[AttendanceDate], s.[EditWindowExpiresAtUtc], s.[IsLocked], s.[OverrideReason],
        s.[OverrideApprovedByUserId], s.[OverrideApprovedAtUtc], s.[UpdatedAtUtc]
    ORDER BY s.[AttendanceDate] DESC, ps.[PeriodNumber] ASC, s.[SessionId] DESC;
END;
GO
