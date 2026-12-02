-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a program regulation by ID or RegulationCode (FR-MST-03).

CREATE PROCEDURE [mst].[usp_MST_Regulation_Upsert]
    @RegulationId          BIGINT        = NULL,
    @ProgramId             BIGINT,
    @RegulationCode        NVARCHAR(32),
    @RegulationName        NVARCHAR(150),
    @EffectiveFromYear     INT,
    @MinAttendancePercent  DECIMAL(5, 2) = 75.00,
    @CondonationMinPercent DECIMAL(5, 2) = 65.00,
    @PassMinTotalPercent   DECIMAL(5, 2) = 40.00,
    @IsActive              BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @RegulationId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [RegulationId]
        FROM [mst].[Regulations]
        WHERE [RegulationCode] = @RegulationCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[Regulations]
        (
            [ProgramId],
            [RegulationCode],
            [RegulationName],
            [EffectiveFromYear],
            [MinAttendancePercent],
            [CondonationMinPercent],
            [PassMinTotalPercent],
            [IsActive]
        )
        VALUES
        (
            @ProgramId,
            @RegulationCode,
            @RegulationName,
            @EffectiveFromYear,
            @MinAttendancePercent,
            @CondonationMinPercent,
            @PassMinTotalPercent,
            @IsActive
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[Regulations]
        SET
            [ProgramId]             = @ProgramId,
            [RegulationCode]        = @RegulationCode,
            [RegulationName]        = @RegulationName,
            [EffectiveFromYear]     = @EffectiveFromYear,
            [MinAttendancePercent]  = @MinAttendancePercent,
            [CondonationMinPercent] = @CondonationMinPercent,
            [PassMinTotalPercent]   = @PassMinTotalPercent,
            [IsActive]              = @IsActive
        WHERE [RegulationId] = @TargetId;
    END

    SELECT @TargetId AS [RegulationId];
END;
GO
