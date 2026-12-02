-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a grading scheme entry per regulation and grade letter (FR-MST-03).

CREATE PROCEDURE [mst].[usp_MST_GradingScheme_Upsert]
    @GradingSchemeEntryId BIGINT        = NULL,
    @RegulationId         BIGINT,
    @GradeLetter          NVARCHAR(8),
    @GradePoint           DECIMAL(4, 2),
    @MinPercent           DECIMAL(5, 2),
    @MaxPercent           DECIMAL(5, 2),
    @IsPassGrade          BIT           = 1,
    @Description          NVARCHAR(64)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @GradingSchemeEntryId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [GradingSchemeEntryId]
        FROM [mst].[GradingSchemeEntries]
        WHERE [RegulationId] = @RegulationId
          AND [GradeLetter] = @GradeLetter;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[GradingSchemeEntries]
        (
            [RegulationId],
            [GradeLetter],
            [GradePoint],
            [MinPercent],
            [MaxPercent],
            [IsPassGrade],
            [Description]
        )
        VALUES
        (
            @RegulationId,
            @GradeLetter,
            @GradePoint,
            @MinPercent,
            @MaxPercent,
            @IsPassGrade,
            @Description
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[GradingSchemeEntries]
        SET
            [RegulationId] = @RegulationId,
            [GradeLetter]  = @GradeLetter,
            [GradePoint]   = @GradePoint,
            [MinPercent]   = @MinPercent,
            [MaxPercent]   = @MaxPercent,
            [IsPassGrade]  = @IsPassGrade,
            [Description]  = @Description
        WHERE [GradingSchemeEntryId] = @TargetId;
    END

    SELECT @TargetId AS [GradingSchemeEntryId];
END;
GO
