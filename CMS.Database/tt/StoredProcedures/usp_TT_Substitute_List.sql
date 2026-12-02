-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists date-specific timetable substitute arrangements with leave, course, room, and faculty details (FR-TT-04).

CREATE PROCEDURE [tt].[usp_TT_Substitute_List]
    @AcademicYearId      BIGINT       = NULL,
    @DepartmentId        BIGINT       = NULL,
    @OriginalFacultyId   BIGINT       = NULL,
    @SubstituteFacultyId BIGINT       = NULL,
    @FromDate            DATE         = NULL,
    @ToDate              DATE         = NULL,
    @Status              NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ts.[SubstituteAssignmentId],
        ts.[TimetableEntryId],
        ts.[LeaveRequestId],
        ts.[SubstitutionDate],
        te.[AcademicYearId],
        ay.[YearCode],
        te.[SemesterNumber],
        te.[SectionId],
        s.[SectionCode],
        p.[ProgramCode],
        p.[DepartmentId],
        d.[DepartmentCode],
        te.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        te.[RoomId],
        r.[RoomCode],
        te.[PeriodSlotId],
        ps.[SlotCode],
        ps.[SlotName],
        ps.[StartTime],
        ps.[EndTime],
        te.[DayOfWeek],
        te.[LabBatchCode],
        ts.[OriginalFacultyId],
        orig.[FullName] AS [OriginalFacultyName],
        ts.[SubstituteFacultyId],
        sub.[FullName] AS [SubstituteFacultyName],
        sub.[Email] AS [SubstituteFacultyEmail],
        ts.[Status],
        ts.[Remarks],
        ts.[AssignedByUserId],
        ts.[CreatedAtUtc],
        ts.[UpdatedAtUtc]
    FROM [tt].[TimetableSubstitutes] AS ts
    INNER JOIN [tt].[TimetableEntries] AS te ON te.[TimetableEntryId] = ts.[TimetableEntryId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = te.[AcademicYearId]
    INNER JOIN [mst].[Sections] AS s ON s.[SectionId] = te.[SectionId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = s.[ProgramId]
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = p.[DepartmentId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = te.[CourseId]
    INNER JOIN [tt].[Rooms] AS r ON r.[RoomId] = te.[RoomId]
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
    INNER JOIN [fac].[FacultyProfiles] AS orig ON orig.[FacultyId] = ts.[OriginalFacultyId]
    INNER JOIN [fac].[FacultyProfiles] AS sub ON sub.[FacultyId] = ts.[SubstituteFacultyId]
    WHERE (@AcademicYearId IS NULL OR te.[AcademicYearId] = @AcademicYearId)
      AND (@DepartmentId IS NULL OR p.[DepartmentId] = @DepartmentId)
      AND (@OriginalFacultyId IS NULL OR ts.[OriginalFacultyId] = @OriginalFacultyId)
      AND (@SubstituteFacultyId IS NULL OR ts.[SubstituteFacultyId] = @SubstituteFacultyId)
      AND (@FromDate IS NULL OR ts.[SubstitutionDate] >= @FromDate)
      AND (@ToDate IS NULL OR ts.[SubstitutionDate] <= @ToDate)
      AND (@Status IS NULL OR ts.[Status] = @Status)
    ORDER BY ts.[SubstitutionDate] DESC, ps.[PeriodNumber] ASC, ts.[SubstituteAssignmentId] DESC;
END;
GO
