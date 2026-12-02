-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates an academic holiday by ID or (AcademicYearId, HolidayDate) (FR-MST-04, FR-MST-05).

CREATE PROCEDURE [mst].[usp_MST_Holiday_Upsert]
    @HolidayId      BIGINT        = NULL,
    @AcademicYearId BIGINT,
    @HolidayDate    DATE,
    @HolidayName    NVARCHAR(150),
    @HolidayType    NVARCHAR(32),
    @IsActive       BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @HolidayId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [HolidayId]
        FROM [mst].[Holidays]
        WHERE [AcademicYearId] = @AcademicYearId
          AND [HolidayDate] = @HolidayDate;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[Holidays]
        (
            [AcademicYearId],
            [HolidayDate],
            [HolidayName],
            [HolidayType],
            [IsActive]
        )
        VALUES
        (
            @AcademicYearId,
            @HolidayDate,
            @HolidayName,
            @HolidayType,
            @IsActive
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[Holidays]
        SET
            [AcademicYearId] = @AcademicYearId,
            [HolidayDate]    = @HolidayDate,
            [HolidayName]    = @HolidayName,
            [HolidayType]    = @HolidayType,
            [IsActive]       = @IsActive
        WHERE [HolidayId] = @TargetId;
    END

    SELECT @TargetId AS [HolidayId];
END;
GO
