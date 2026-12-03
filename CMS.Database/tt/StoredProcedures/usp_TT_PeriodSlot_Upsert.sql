-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a timetable period slot and validates non-overlapping times within the same shift and scope (FR-TT-01).

CREATE PROCEDURE [tt].[usp_TT_PeriodSlot_Upsert]
    @PeriodSlotId   BIGINT       = NULL,
    @AcademicYearId BIGINT       = NULL,
    @SlotCode       NVARCHAR(16),
    @SlotName       NVARCHAR(80),
    @ShiftName      NVARCHAR(32) = N'Day',
    @PeriodNumber   INT,
    @StartTime      TIME(0),
    @EndTime        TIME(0),
    @IsBreak        BIT          = 0,
    @WorkingDaysCsv NVARCHAR(32) = N'1,2,3,4,5,6',
    @IsActive       BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @EndTime <= @StartTime
    BEGIN
        THROW 50101, N'Period slot EndTime must be later than StartTime.', 1;
    END;

    IF @PeriodNumber < 1 OR @PeriodNumber > 20
    BEGIN
        THROW 50101, N'PeriodNumber must be between 1 and 20.', 1;
    END;

    IF @AcademicYearId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [mst].[AcademicYears] WHERE [AcademicYearId] = @AcademicYearId)
    BEGIN
        THROW 50105, N'Target academic year does not exist.', 1;
    END;

    BEGIN TRAN;

    DECLARE @TargetId BIGINT = @PeriodSlotId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [PeriodSlotId]
        FROM [tt].[PeriodSlots] WITH (UPDLOCK, HOLDLOCK)
        WHERE [SlotCode] = @SlotCode
          AND (
              ([AcademicYearId] IS NULL AND @AcademicYearId IS NULL)
              OR [AcademicYearId] = @AcademicYearId
          );
    END

    IF @IsActive = 1
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM [tt].[PeriodSlots] WITH (UPDLOCK, HOLDLOCK)
            WHERE [IsActive] = 1
              AND [ShiftName] = @ShiftName
              AND (
                  ([AcademicYearId] IS NULL AND @AcademicYearId IS NULL)
                  OR [AcademicYearId] = @AcademicYearId
              )
              AND [StartTime] < @EndTime
              AND [EndTime] > @StartTime
              AND (@TargetId IS NULL OR [PeriodSlotId] <> @TargetId)
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50101, N'Period slot time overlaps an existing active slot in the same shift.', 1;
        END;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [tt].[PeriodSlots]
        (
            [AcademicYearId],
            [SlotCode],
            [SlotName],
            [ShiftName],
            [PeriodNumber],
            [StartTime],
            [EndTime],
            [IsBreak],
            [WorkingDaysCsv],
            [IsActive],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @AcademicYearId,
            @SlotCode,
            @SlotName,
            @ShiftName,
            @PeriodNumber,
            @StartTime,
            @EndTime,
            @IsBreak,
            @WorkingDaysCsv,
            @IsActive,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [tt].[PeriodSlots]
        SET
            [AcademicYearId] = @AcademicYearId,
            [SlotCode]       = @SlotCode,
            [SlotName]       = @SlotName,
            [ShiftName]      = @ShiftName,
            [PeriodNumber]   = @PeriodNumber,
            [StartTime]      = @StartTime,
            [EndTime]        = @EndTime,
            [IsBreak]        = @IsBreak,
            [WorkingDaysCsv] = @WorkingDaysCsv,
            [IsActive]       = @IsActive,
            [UpdatedAtUtc]   = SYSUTCDATETIME()
        WHERE [PeriodSlotId] = @TargetId;
    END

    COMMIT TRAN;

    SELECT @TargetId AS [PeriodSlotId];
END;
GO
