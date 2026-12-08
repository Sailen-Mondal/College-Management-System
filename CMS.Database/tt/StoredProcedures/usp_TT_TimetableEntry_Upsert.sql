-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Creates or updates a timetable entry with atomic 4-way clash detection across faculty, room, section+batch A/B/C, and open-elective cohort (FR-TT-02).

CREATE PROCEDURE [tt].[usp_TT_TimetableEntry_Upsert]
    @TimetableEntryId  BIGINT        = NULL,
    @AcademicYearId    BIGINT,
    @SemesterId        BIGINT        = NULL,
    @SemesterNumber    INT,
    @SectionId         BIGINT,
    @CourseId          BIGINT,
    @FacultyId         BIGINT,
    @RoomId            BIGINT,
    @PeriodSlotId      BIGINT,
    @DayOfWeek         TINYINT,
    @SessionType       NVARCHAR(24)  = N'Theory',
    @LabBatchCode      NVARCHAR(16)  = N'ALL',
    @ElectiveGroupCode NVARCHAR(32)  = NULL,
    @EffectiveFrom     DATE          = NULL,
    @EffectiveTo       DATE          = NULL,
    @Remarks           NVARCHAR(300) = NULL,
    @IsActive          BIT           = 1,
    @CreatedByUserId   BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @DayOfWeek < 1 OR @DayOfWeek > 7
    BEGIN
        THROW 50105, N'DayOfWeek must be between 1 (Monday) and 7 (Sunday).', 1;
    END;

    IF @EffectiveFrom IS NOT NULL AND @EffectiveTo IS NOT NULL AND @EffectiveTo < @EffectiveFrom
    BEGIN
        THROW 50105, N'EffectiveTo cannot be earlier than EffectiveFrom.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [mst].[AcademicYears] WHERE [AcademicYearId] = @AcademicYearId)
    BEGIN
        THROW 50105, N'Target academic year does not exist.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [mst].[Sections] WHERE [SectionId] = @SectionId AND [AcademicYearId] = @AcademicYearId AND [IsActive] = 1)
    BEGIN
        THROW 50105, N'Target section does not match academic year or is inactive.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [mst].[Courses] WHERE [CourseId] = @CourseId AND [IsActive] = 1)
    BEGIN
        THROW 50105, N'Target course does not exist or is inactive.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [fac].[FacultyProfiles] WHERE [FacultyId] = @FacultyId AND [EmploymentStatus] = N'Active')
    BEGIN
        THROW 50105, N'Target faculty profile does not exist or is not Active.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [tt].[Rooms] WHERE [RoomId] = @RoomId AND [IsActive] = 1)
    BEGIN
        THROW 50105, N'Target room or lab does not exist or is inactive.', 1;
    END;

    DECLARE @SlotStartTime TIME(0);
    DECLARE @SlotEndTime TIME(0);
    DECLARE @IsBreak BIT;
    DECLARE @WorkingDaysCsv NVARCHAR(32);

    SELECT
        @SlotStartTime  = [StartTime],
        @SlotEndTime    = [EndTime],
        @IsBreak        = [IsBreak],
        @WorkingDaysCsv = [WorkingDaysCsv]
    FROM [tt].[PeriodSlots]
    WHERE [PeriodSlotId] = @PeriodSlotId
      AND [IsActive] = 1;

    IF @SlotStartTime IS NULL
    BEGIN
        THROW 50105, N'Target period slot does not exist or is inactive.', 1;
    END;

    IF @IsBreak = 1
    BEGIN
        THROW 50106, N'Classes cannot be scheduled inside a break period slot.', 1;
    END;

    IF N',' + REPLACE(@WorkingDaysCsv, N' ', N'') + N',' NOT LIKE N'%,' + CAST(@DayOfWeek AS NVARCHAR(2)) + N',%'
    BEGIN
        THROW 50106, N'Selected DayOfWeek is not an active working day for this period slot.', 1;
    END;

    DECLARE @NormBatch NVARCHAR(16) = UPPER(LTRIM(RTRIM(ISNULL(@LabBatchCode, N'ALL'))));
    DECLARE @NormElective NVARCHAR(32) = NULLIF(UPPER(LTRIM(RTRIM(@ElectiveGroupCode))), N'');

    BEGIN TRAN;

    IF @TimetableEntryId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [tt].[TimetableEntries] WITH (UPDLOCK, HOLDLOCK) WHERE [TimetableEntryId] = @TimetableEntryId)
    BEGIN
        ROLLBACK TRAN;
        THROW 50120, N'Target timetable entry was not found.', 1;
    END;

    IF @IsActive = 1
    BEGIN
        -- 1. Faculty clash check (across concurrent odd/even semesters)
        IF EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[AcademicYearId] = @AcademicYearId
              AND (te.[SemesterNumber] % 2) = (@SemesterNumber % 2)
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[FacultyId] = @FacultyId
              AND (@TimetableEntryId IS NULL OR te.[TimetableEntryId] <> @TimetableEntryId)
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50111, N'Faculty clash: selected faculty is already scheduled in an overlapping period slot.', 1;
        END;

        -- 2. Room clash check (across concurrent odd/even semesters)
        IF EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[AcademicYearId] = @AcademicYearId
              AND (te.[SemesterNumber] % 2) = (@SemesterNumber % 2)
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[RoomId] = @RoomId
              AND (@TimetableEntryId IS NULL OR te.[TimetableEntryId] <> @TimetableEntryId)
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50112, N'Room clash: selected room or lab is already occupied in an overlapping period slot.', 1;
        END;

        -- 3. Section + Lab Batch A/B/C split clash check
        IF EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[AcademicYearId] = @AcademicYearId
              AND te.[SemesterNumber] = @SemesterNumber
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[SectionId] = @SectionId
              AND (
                  te.[LabBatchCode] = N'ALL'
                  OR @NormBatch = N'ALL'
                  OR te.[LabBatchCode] = @NormBatch
              )
              AND (@TimetableEntryId IS NULL OR te.[TimetableEntryId] <> @TimetableEntryId)
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50113, N'Section/Batch clash: section or lab batch is already scheduled in an overlapping period slot.', 1;
        END;

        -- 4. Open-elective cohort clash check
        IF @NormElective IS NOT NULL AND EXISTS (
            SELECT 1
            FROM [tt].[TimetableEntries] AS te WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN [tt].[PeriodSlots] AS ps ON ps.[PeriodSlotId] = te.[PeriodSlotId]
            WHERE te.[IsActive] = 1
              AND te.[AcademicYearId] = @AcademicYearId
              AND te.[SemesterNumber] = @SemesterNumber
              AND te.[DayOfWeek] = @DayOfWeek
              AND ps.[StartTime] < @SlotEndTime
              AND ps.[EndTime] > @SlotStartTime
              AND (@EffectiveFrom IS NULL OR te.[EffectiveTo] IS NULL OR te.[EffectiveTo] >= @EffectiveFrom)
              AND (@EffectiveTo IS NULL OR te.[EffectiveFrom] IS NULL OR te.[EffectiveFrom] <= @EffectiveTo)
              AND te.[ElectiveGroupCode] = @NormElective
              AND (@TimetableEntryId IS NULL OR te.[TimetableEntryId] <> @TimetableEntryId)
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50114, N'Open-elective cohort clash: elective group already has a session in an overlapping period slot.', 1;
        END;
    END

    DECLARE @TargetId BIGINT = @TimetableEntryId;

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [tt].[TimetableEntries]
        (
            [AcademicYearId],
            [SemesterId],
            [SemesterNumber],
            [SectionId],
            [CourseId],
            [FacultyId],
            [RoomId],
            [PeriodSlotId],
            [DayOfWeek],
            [SessionType],
            [LabBatchCode],
            [ElectiveGroupCode],
            [EffectiveFrom],
            [EffectiveTo],
            [Remarks],
            [IsActive],
            [CreatedByUserId],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @AcademicYearId,
            @SemesterId,
            @SemesterNumber,
            @SectionId,
            @CourseId,
            @FacultyId,
            @RoomId,
            @PeriodSlotId,
            @DayOfWeek,
            @SessionType,
            @NormBatch,
            @NormElective,
            @EffectiveFrom,
            @EffectiveTo,
            @Remarks,
            @IsActive,
            @CreatedByUserId,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [tt].[TimetableEntries]
        SET
            [AcademicYearId]    = @AcademicYearId,
            [SemesterId]        = @SemesterId,
            [SemesterNumber]    = @SemesterNumber,
            [SectionId]         = @SectionId,
            [CourseId]          = @CourseId,
            [FacultyId]         = @FacultyId,
            [RoomId]            = @RoomId,
            [PeriodSlotId]      = @PeriodSlotId,
            [DayOfWeek]         = @DayOfWeek,
            [SessionType]       = @SessionType,
            [LabBatchCode]      = @NormBatch,
            [ElectiveGroupCode] = @NormElective,
            [EffectiveFrom]     = @EffectiveFrom,
            [EffectiveTo]       = @EffectiveTo,
            [Remarks]           = @Remarks,
            [IsActive]          = @IsActive,
            [UpdatedAtUtc]      = SYSUTCDATETIME()
        WHERE [TimetableEntryId] = @TargetId;
    END

    COMMIT TRAN;

    SELECT @TargetId AS [TimetableEntryId];
END;
GO
