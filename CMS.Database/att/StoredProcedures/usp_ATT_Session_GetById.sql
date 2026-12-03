-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Retrieves a single attendance session header with course, section, and override metadata (FR-ATT-01, FR-ATT-02).

CREATE PROCEDURE [att].[usp_ATT_Session_GetById]
    @SessionId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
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
        s.[UpdatedAtUtc]
    FROM [att].[AttendanceSessions] AS s
    INNER JOIN [mst].[Sections] AS sec ON sec.[SectionId] = s.[SectionId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = sec.[ProgramId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = s.[CourseId]
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = s.[FacultyId]
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = s.[PeriodSlotId]
    WHERE s.[SessionId] = @SessionId;
END;
GO
