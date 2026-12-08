-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists active faculty members available to substitute for a timetable entry on a specific date without leave or slot clashes (FR-TT-04).

CREATE PROCEDURE [tt].[usp_TT_AvailableSubstitutes_List]
    @TimetableEntryId BIGINT,
    @SubstitutionDate DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @AcademicYearId BIGINT;
    DECLARE @SemesterNumber INT;
    DECLARE @OriginalFacultyId BIGINT;
    DECLARE @EntryDayOfWeek TINYINT;
    DECLARE @SlotStartTime TIME(0);
    DECLARE @SlotEndTime TIME(0);

    SELECT
        @AcademicYearId    = te.[AcademicYearId],
        @SemesterNumber    = te.[SemesterNumber],
        @OriginalFacultyId = te.[FacultyId],
        @EntryDayOfWeek    = te.[DayOfWeek],
        @SlotStartTime     = ps.[StartTime],
        @SlotEndTime       = ps.[EndTime]
    FROM [tt].[TimetableEntries] AS te
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
    WHERE te.[TimetableEntryId] = @TimetableEntryId
      AND te.[IsActive] = 1;

    IF @OriginalFacultyId IS NULL
    BEGIN
        THROW 50120, N'Active timetable entry was not found.', 1;
    END;

    SELECT
        f.[FacultyId],
        f.[EmployeeCode],
        f.[FullName],
        f.[Designation],
        f.[DepartmentId],
        d.[DepartmentCode],
        f.[Email]
    FROM [fac].[FacultyProfiles] AS f
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    WHERE f.[EmploymentStatus] = N'Active'
      AND f.[FacultyId] <> @OriginalFacultyId
      AND NOT EXISTS (
          SELECT 1
          FROM [fac].[FacultyLeaveRequests] AS lr
          WHERE lr.[FacultyId] = f.[FacultyId]
            AND lr.[Status] IN (N'Approved', N'HodApproved')
            AND lr.[FromDate] <= @SubstitutionDate
            AND lr.[ToDate] >= @SubstitutionDate
      )
      AND NOT EXISTS (
          SELECT 1
          FROM [tt].[TimetableEntries] AS te2
          INNER JOIN [tt].[PeriodSlots] AS ps2 ON ps2.[PeriodSlotId] = te2.[PeriodSlotId]
          WHERE te2.[IsActive] = 1
            AND te2.[AcademicYearId] = @AcademicYearId
            AND (te2.[SemesterNumber] % 2) = (@SemesterNumber % 2)
            AND te2.[DayOfWeek] = @EntryDayOfWeek
            AND te2.[FacultyId] = f.[FacultyId]
            AND ps2.[StartTime] < @SlotEndTime
            AND ps2.[EndTime] > @SlotStartTime
            AND (te2.[EffectiveFrom] IS NULL OR te2.[EffectiveFrom] <= @SubstitutionDate)
            AND (te2.[EffectiveTo] IS NULL OR te2.[EffectiveTo] >= @SubstitutionDate)
      )
      AND NOT EXISTS (
          SELECT 1
          FROM [tt].[TimetableSubstitutes] AS ts
          INNER JOIN [tt].[TimetableEntries] AS te3 ON te3.[TimetableEntryId] = ts.[TimetableEntryId]
          INNER JOIN [tt].[PeriodSlots] AS ps3 ON ps3.[PeriodSlotId] = te3.[PeriodSlotId]
          WHERE ts.[SubstitutionDate] = @SubstitutionDate
            AND ts.[SubstituteFacultyId] = f.[FacultyId]
            AND ts.[Status] IN (N'Assigned', N'Confirmed')
            AND ps3.[StartTime] < @SlotEndTime
            AND ps3.[EndTime] > @SlotStartTime
      )
    ORDER BY d.[DepartmentCode] ASC, f.[FullName] ASC;
END;
GO
