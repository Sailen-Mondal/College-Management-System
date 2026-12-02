-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates an academic section or batch (FR-MST-02).

CREATE PROCEDURE [mst].[usp_MST_Section_Upsert]
    @SectionId      BIGINT       = NULL,
    @ProgramId      BIGINT,
    @AcademicYearId BIGINT,
    @SemesterNumber INT,
    @SectionCode    NVARCHAR(32),
    @BatchLabel     NVARCHAR(32) = NULL,
    @MaxStrength    INT          = 60,
    @IsActive       BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @SectionId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [SectionId]
        FROM [mst].[Sections]
        WHERE [ProgramId] = @ProgramId
          AND [AcademicYearId] = @AcademicYearId
          AND [SemesterNumber] = @SemesterNumber
          AND [SectionCode] = @SectionCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[Sections]
        (
            [ProgramId],
            [AcademicYearId],
            [SemesterNumber],
            [SectionCode],
            [BatchLabel],
            [MaxStrength],
            [IsActive]
        )
        VALUES
        (
            @ProgramId,
            @AcademicYearId,
            @SemesterNumber,
            @SectionCode,
            @BatchLabel,
            @MaxStrength,
            @IsActive
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[Sections]
        SET
            [ProgramId]      = @ProgramId,
            [AcademicYearId] = @AcademicYearId,
            [SemesterNumber] = @SemesterNumber,
            [SectionCode]    = @SectionCode,
            [BatchLabel]     = @BatchLabel,
            [MaxStrength]    = @MaxStrength,
            [IsActive]       = @IsActive
        WHERE [SectionId] = @TargetId;
    END

    SELECT @TargetId AS [SectionId];
END;
GO
