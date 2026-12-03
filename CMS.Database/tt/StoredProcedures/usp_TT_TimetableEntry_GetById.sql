-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Retrieves a single timetable entry with full joined metadata by TimetableEntryId (FR-TT-02).

CREATE PROCEDURE [tt].[usp_TT_TimetableEntry_GetById]
    @TimetableEntryId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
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
    WHERE te.[TimetableEntryId] = @TimetableEntryId;
END;
GO
