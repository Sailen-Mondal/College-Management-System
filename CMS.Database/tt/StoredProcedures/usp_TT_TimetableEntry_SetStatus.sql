-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Activates or deactivates a timetable entry, enforcing 4-way clash checks on reactivation (FR-TT-02).

CREATE PROCEDURE [tt].[usp_TT_TimetableEntry_SetStatus]
    @TimetableEntryId BIGINT,
    @IsActive         BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    DECLARE @AcademicYearId BIGINT;
    DECLARE @SemesterNumber INT;
    DECLARE @SectionId BIGINT;
    DECLARE @FacultyId BIGINT;
    DECLARE @RoomId BIGINT;
    DECLARE @DayOfWeek TINYINT;
    DECLARE @LabBatchCode NVARCHAR(16);
    DECLARE @ElectiveGroupCode NVARCHAR(32);
    DECLARE @EffectiveFrom DATE;
    DECLARE @EffectiveTo DATE;
    DECLARE @SlotStartTime TIME(0);
    DECLARE @SlotEndTime TIME(0);

    SELECT
        @AcademicYearId    = te.[AcademicYearId],
        @SemesterNumber    = te.[SemesterNumber],
        @SectionId         = te.[SectionId],
        @FacultyId         = te.[FacultyId],
        @RoomId            = te.[RoomId],
        @DayOfWeek         = te.[DayOfWeek],
        @LabBatchCode      = te.[LabBatchCode],
        @ElectiveGroupCode = te.[ElectiveGroupCode],
        @EffectiveFrom     = te.[EffectiveFrom],
        @EffectiveTo       = te.[EffectiveTo],
        @SlotStartTime     = ps.[StartTime],
        @SlotEndTime       = ps.[EndTime]
    FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
    WHERE te.[TimetableEntryId] = @TimetableEntryId;

    IF @AcademicYearId IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50120, N'Target timetable entry was not found.', 1;
    END;

    IF @IsActive = 1
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[TimetableEntryId] <> @TimetableEntryId
              AND te.[AcademicYearId] = @AcademicYearId
              AND (te.[SemesterNumber] % 2) = (@SemesterNumber % 2)
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[FacultyId] = @FacultyId
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50111, N'Cannot reactivate: faculty clash detected in overlapping slot.', 1;
        END;

        IF EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[TimetableEntryId] <> @TimetableEntryId
              AND te.[AcademicYearId] = @AcademicYearId
              AND (te.[SemesterNumber] % 2) = (@SemesterNumber % 2)
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[RoomId] = @RoomId
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50112, N'Cannot reactivate: room clash detected in overlapping slot.', 1;
        END;

        IF EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[TimetableEntryId] <> @TimetableEntryId
              AND te.[AcademicYearId] = @AcademicYearId
              AND te.[SemesterNumber] = @SemesterNumber
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[SectionId] = @SectionId
              AND (te.[LabBatchCode] = N'ALL' OR @LabBatchCode = N'ALL' OR te.[LabBatchCode] = @LabBatchCode)
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50113, N'Cannot reactivate: section or lab batch clash detected in overlapping slot.', 1;
        END;

        IF @ElectiveGroupCode IS NOT NULL AND EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[TimetableEntryId] <> @TimetableEntryId
              AND te.[AcademicYearId] = @AcademicYearId
              AND te.[SemesterNumber] = @SemesterNumber
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[ElectiveGroupCode] = @ElectiveGroupCode
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50114, N'Cannot reactivate: open-elective cohort clash detected in overlapping slot.', 1;
        END;
    END

    UPDATE [tt].[TimetableEntries]
    SET
        [IsActive]     = @IsActive,
        [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [TimetableEntryId] = @TimetableEntryId;

    DECLARE @Rows INT = @@ROWCOUNT;

    COMMIT TRAN;

    SELECT @Rows AS [UpdatedCount];
END;
GO
