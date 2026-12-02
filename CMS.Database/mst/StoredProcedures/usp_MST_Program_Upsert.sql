-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates an academic program by ID or ProgramCode (FR-MST-02, FR-MST-05).

CREATE PROCEDURE [mst].[usp_MST_Program_Upsert]
    @ProgramId      BIGINT        = NULL,
    @DepartmentId   BIGINT,
    @ProgramCode    NVARCHAR(32),
    @ProgramName    NVARCHAR(150),
    @DegreeLevel    NVARCHAR(16),
    @DurationYears  INT,
    @TotalSemesters INT,
    @IntakeCapacity INT           = 60,
    @IsActive       BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @ProgramId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [ProgramId]
        FROM [mst].[Programs]
        WHERE [ProgramCode] = @ProgramCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[Programs]
        (
            [DepartmentId],
            [ProgramCode],
            [ProgramName],
            [DegreeLevel],
            [DurationYears],
            [TotalSemesters],
            [IntakeCapacity],
            [IsActive],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @DepartmentId,
            @ProgramCode,
            @ProgramName,
            @DegreeLevel,
            @DurationYears,
            @TotalSemesters,
            @IntakeCapacity,
            @IsActive,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[Programs]
        SET
            [DepartmentId]   = @DepartmentId,
            [ProgramCode]    = @ProgramCode,
            [ProgramName]    = @ProgramName,
            [DegreeLevel]    = @DegreeLevel,
            [DurationYears]  = @DurationYears,
            [TotalSemesters] = @TotalSemesters,
            [IntakeCapacity] = @IntakeCapacity,
            [IsActive]       = @IsActive,
            [UpdatedAtUtc]   = SYSUTCDATETIME()
        WHERE [ProgramId] = @TargetId;
    END

    SELECT @TargetId AS [ProgramId];
END;
GO
