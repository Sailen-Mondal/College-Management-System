-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists timetable entries with joined academic, section, course, faculty, room, and period metadata (FR-TT-02, FR-TT-03).

CREATE PROCEDURE [tt].[usp_TT_TimetableEntry_List]
    @AcademicYearId    BIGINT       = NULL,
    @SemesterNumber    INT          = NULL,
    @SectionId         BIGINT       = NULL,
    @FacultyId         BIGINT       = NULL,
    @RoomId            BIGINT       = NULL,
    @DepartmentId      BIGINT       = NULL,
    @DayOfWeek         TINYINT      = NULL,
    @ElectiveGroupCode NVARCHAR(32) = NULL,
    @ActiveOnly        BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        te.[TimetableEntryId],
        te.[AcademicYearId],
        ay.[YearCode],
        te.[SemesterId],
        te.[SemesterNumber],
        te.[SectionId],
        s.[SectionCode],
        p.[ProgramId],
        p.[ProgramCode],
        p.[DepartmentId],
        d.[DepartmentCode],
        te.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        c.[CourseType],
        te.[FacultyId],
        f.[EmployeeCode] AS [FacultyEmployeeCode],
        f.[FullName] AS [FacultyName],
        f.[Email] AS [FacultyEmail],
        te.[RoomId],
        r.[RoomCode],
        r.[RoomName],
        r.[RoomType],
        te.[PeriodSlotId],
        ps.[SlotCode],
        ps.[SlotName],
        ps.[PeriodNumber],
        ps.[StartTime],
        ps.[EndTime],
        te.[DayOfWeek],
        te.[SessionType],
        te.[LabBatchCode],
        te.[ElectiveGroupCode],
        te.[EffectiveFrom],
        te.[EffectiveTo],
        te.[Remarks],
        te.[IsActive],
        te.[CreatedAtUtc],
        te.[UpdatedAtUtc]
    FROM [tt].[TimetableEntries] AS te
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = te.[AcademicYearId]
    INNER JOIN [mst].[Sections] AS s ON s.[SectionId] = te.[SectionId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = s.[ProgramId]
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = p.[DepartmentId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = te.[CourseId]
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = te.[FacultyId]
    INNER JOIN [tt].[Rooms] AS r ON r.[RoomId] = te.[RoomId]
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
    WHERE (@AcademicYearId IS NULL OR te.[AcademicYearId] = @AcademicYearId)
      AND (@SemesterNumber IS NULL OR te.[SemesterNumber] = @SemesterNumber)
      AND (@SectionId IS NULL OR te.[SectionId] = @SectionId)
      AND (@FacultyId IS NULL OR te.[FacultyId] = @FacultyId)
      AND (@RoomId IS NULL OR te.[RoomId] = @RoomId)
      AND (@DepartmentId IS NULL OR p.[DepartmentId] = @DepartmentId)
      AND (@DayOfWeek IS NULL OR te.[DayOfWeek] = @DayOfWeek)
      AND (@ElectiveGroupCode IS NULL OR te.[ElectiveGroupCode] = @ElectiveGroupCode)
      AND (@ActiveOnly IS NULL OR te.[IsActive] = @ActiveOnly)
    ORDER BY te.[DayOfWeek] ASC, ps.[PeriodNumber] ASC, ps.[StartTime] ASC, p.[ProgramCode] ASC, s.[SectionCode] ASC, te.[LabBatchCode] ASC;
END;
GO
