-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Assigns a substitute faculty for a timetable entry on a specific date after verifying approved leave and slot availability (FR-TT-04).

CREATE PROCEDURE [tt].[usp_TT_Substitute_Assign]
    @TimetableEntryId    BIGINT,
    @SubstitutionDate    DATE,
    @SubstituteFacultyId BIGINT,
    @LeaveRequestId      BIGINT        = NULL,
    @Remarks             NVARCHAR(300) = NULL,
    @AssignedByUserId    BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @AcademicYearId BIGINT;
    DECLARE @SemesterNumber INT;
    DECLARE @OriginalFacultyId BIGINT;
    DECLARE @EntryDayOfWeek TINYINT;
    DECLARE @SlotStartTime TIME(0);
    DECLARE @SlotEndTime TIME(0);
    DECLARE @EffectiveFrom DATE;
    DECLARE @EffectiveTo DATE;

    SELECT
        @AcademicYearId    = te.[AcademicYearId],
        @SemesterNumber    = te.[SemesterNumber],
        @OriginalFacultyId = te.[FacultyId],
        @EntryDayOfWeek    = te.[DayOfWeek],
        @SlotStartTime     = ps.[StartTime],
        @SlotEndTime       = ps.[EndTime],
        @EffectiveFrom     = te.[EffectiveFrom],
        @EffectiveTo       = te.[EffectiveTo]
    FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
    WHERE te.[TimetableEntryId] = @TimetableEntryId
      AND te.[IsActive] = 1;

    IF @OriginalFacultyId IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50120, N'Active timetable entry was not found.', 1;
    END;

    IF (@EffectiveFrom IS NOT NULL AND @SubstitutionDate < @EffectiveFrom)
       OR (@EffectiveTo IS NOT NULL AND @SubstitutionDate > @EffectiveTo)
    BEGIN
        ROLLBACK TRAN;
        THROW 50121, N'SubstitutionDate falls outside the effective date range of this timetable entry.', 1;
    END;

    DECLARE @IsoDayOfWeek TINYINT = CAST((((DATEDIFF(DAY, CAST('1900-01-01' AS DATE), @SubstitutionDate) % 7) + 7) % 7 + 1) AS TINYINT);
    IF @IsoDayOfWeek <> @EntryDayOfWeek
    BEGIN
        ROLLBACK TRAN;
        THROW 50121, N'SubstitutionDate day of week does not match the timetable entry schedule.', 1;
    END;

    IF @SubstituteFacultyId = @OriginalFacultyId
       OR NOT EXISTS (SELECT 1 FROM [fac].[FacultyProfiles] WHERE [FacultyId] = @SubstituteFacultyId AND [EmploymentStatus] = N'Active')
    BEGIN
        ROLLBACK TRAN;
        THROW 50123, N'Substitute faculty must be another Active faculty member.', 1;
    END;

    -- Verify original faculty has an Approved leave in fac.FacultyLeaveRequests covering @SubstitutionDate.
    DECLARE @ResolvedLeaveRequestId BIGINT = NULL;
    SELECT TOP (1) @ResolvedLeaveRequestId = lr.[LeaveRequestId]
    FROM [fac].[FacultyLeaveRequests] AS lr
    WHERE lr.[FacultyId] = @OriginalFacultyId
      AND lr.[Status] = N'Approved'
      AND lr.[FromDate] <= @SubstitutionDate
      AND lr.[ToDate] >= @SubstitutionDate
      AND (@LeaveRequestId IS NULL OR lr.[LeaveRequestId] = @LeaveRequestId)
    ORDER BY lr.[LeaveRequestId] DESC;

    IF @ResolvedLeaveRequestId IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50122, N'Original faculty does not have an Approved leave covering this substitution date.', 1;
    END;

    -- Ensure substitute faculty is not themselves on approved/HOD-approved leave on @SubstitutionDate.
    IF EXISTS (
        SELECT 1
        FROM [fac].[FacultyLeaveRequests] AS lr
        WHERE lr.[FacultyId] = @SubstituteFacultyId
          AND lr.[Status] IN (N'Approved', N'HodApproved')
          AND lr.[FromDate] <= @SubstitutionDate
          AND lr.[ToDate] >= @SubstitutionDate
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50124, N'Substitute faculty is on leave on the selected substitution date.', 1;
    END;

    -- Ensure substitute faculty has no regular timetable class overlapping this slot.
    IF EXISTS (
        SELECT 1
        FROM [tt].[TimetableEntries] AS te
        INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
        WHERE te.[IsActive] = 1
          AND te.[AcademicYearId] = @AcademicYearId
          AND (te.[SemesterNumber] % 2) = (@SemesterNumber % 2)
          AND te.[DayOfWeek] = @EntryDayOfWeek
          AND te.[FacultyId] = @SubstituteFacultyId
          AND ps.[StartTime] < @SlotEndTime
          AND ps.[EndTime] > @SlotStartTime
          AND (te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @SubstitutionDate)
          AND (te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @SubstitutionDate)
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50125, N'Substitute faculty already has a scheduled class in an overlapping period slot.', 1;
    END;

    -- Ensure substitute faculty is not already covering another overlapping substitute assignment on @SubstitutionDate.
    IF EXISTS (
        SELECT 1
        FROM [tt].[TimetableSubstitutes] AS ts WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN [tt].[TimetableEntries] AS te ON te.[TimetableEntryId] = ts.[TimetableEntryId]
        INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
        WHERE ts.[SubstitutionDate] = @SubstitutionDate
          AND ts.[SubstituteFacultyId] = @SubstituteFacultyId
          AND ts.[Status] IN (N'Assigned', N'Confirmed')
          AND ts.[TimetableEntryId] <> @TimetableEntryId
          AND ps.[StartTime] < @SlotEndTime
          AND ps.[EndTime] > @SlotStartTime
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50126, N'Substitute faculty is already assigned to another class in an overlapping slot on this date.', 1;
    END;

    IF EXISTS (
        SELECT 1
        FROM [tt].[TimetableSubstitutes] WITH (UPDLOCK, HOLDLOCK)
        WHERE [TimetableEntryId] = @TimetableEntryId
          AND [SubstitutionDate] = @SubstitutionDate
          AND [Status] <> N'Cancelled'
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50127, N'An active substitute assignment already exists for this class and date.', 1;
    END;

    INSERT INTO [tt].[TimetableSubstitutes]
    (
        [TimetableEntryId],
        [LeaveRequestId],
        [SubstitutionDate],
        [OriginalFacultyId],
        [SubstituteFacultyId],
        [Status],
        [Remarks],
        [AssignedByUserId],
        [CreatedAtUtc],
        [UpdatedAtUtc]
    )
    VALUES
    (
        @TimetableEntryId,
        @ResolvedLeaveRequestId,
        @SubstitutionDate,
        @OriginalFacultyId,
        @SubstituteFacultyId,
        N'Assigned',
        @Remarks,
        @AssignedByUserId,
        SYSUTCDATETIME(),
        SYSUTCDATETIME()
    );

    DECLARE @TargetId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    COMMIT TRAN;

    SELECT @TargetId AS [SubstituteAssignmentId];
END;
GO
