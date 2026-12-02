-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates an academic year while preserving single default year invariant (FR-MST-01, CR #2).

CREATE PROCEDURE [mst].[usp_MST_AcademicYear_Upsert]
    @AcademicYearId   BIGINT        = NULL,
    @YearCode         NVARCHAR(32),
    @YearName         NVARCHAR(100),
    @StartDate        DATE,
    @EndDate          DATE,
    @LifecycleState   NVARCHAR(32)  = N'Draft',
    @IsCurrentDefault BIT           = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF @IsCurrentDefault = 1
    BEGIN
        UPDATE [mst].[AcademicYears]
        SET
            [IsCurrentDefault] = 0,
            [UpdatedAtUtc]     = SYSUTCDATETIME()
        WHERE [IsCurrentDefault] = 1
          AND (@AcademicYearId IS NULL OR [AcademicYearId] <> @AcademicYearId)
          AND [YearCode] <> @YearCode;
    END

    DECLARE @TargetId BIGINT = @AcademicYearId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [AcademicYearId]
        FROM [mst].[AcademicYears]
        WHERE [YearCode] = @YearCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[AcademicYears]
        (
            [YearCode],
            [YearName],
            [StartDate],
            [EndDate],
            [LifecycleState],
            [IsCurrentDefault],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @YearCode,
            @YearName,
            @StartDate,
            @EndDate,
            @LifecycleState,
            @IsCurrentDefault,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[AcademicYears]
        SET
            [YearCode]         = @YearCode,
            [YearName]         = @YearName,
            [StartDate]        = @StartDate,
            [EndDate]          = @EndDate,
            [LifecycleState]   = @LifecycleState,
            [IsCurrentDefault] = @IsCurrentDefault,
            [UpdatedAtUtc]     = SYSUTCDATETIME()
        WHERE [AcademicYearId] = @TargetId;
    END

    COMMIT TRAN;

    SELECT @TargetId AS [AcademicYearId];
END;
GO
