-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a semester scoped to an academic year (FR-MST-01).

CREATE PROCEDURE [mst].[usp_MST_Semester_Upsert]
    @SemesterId     BIGINT       = NULL,
    @AcademicYearId BIGINT,
    @SemesterNumber INT,
    @SemesterName   NVARCHAR(64),
    @StartDate      DATE,
    @EndDate        DATE,
    @IsActive       BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @SemesterId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [SemesterId]
        FROM [mst].[Semesters]
        WHERE [AcademicYearId] = @AcademicYearId
          AND [SemesterNumber] = @SemesterNumber;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[Semesters]
        (
            [AcademicYearId],
            [SemesterNumber],
            [SemesterName],
            [StartDate],
            [EndDate],
            [IsActive]
        )
        VALUES
        (
            @AcademicYearId,
            @SemesterNumber,
            @SemesterName,
            @StartDate,
            @EndDate,
            @IsActive
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[Semesters]
        SET
            [AcademicYearId] = @AcademicYearId,
            [SemesterNumber] = @SemesterNumber,
            [SemesterName]   = @SemesterName,
            [StartDate]      = @StartDate,
            [EndDate]        = @EndDate,
            [IsActive]       = @IsActive
        WHERE [SemesterId] = @TargetId;
    END

    SELECT @TargetId AS [SemesterId];
END;
GO
