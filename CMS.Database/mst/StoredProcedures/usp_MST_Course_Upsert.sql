-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a course or subject by ID or CourseCode (FR-MST-02, FR-MST-05).

CREATE PROCEDURE [mst].[usp_MST_Course_Upsert]
    @CourseId         BIGINT        = NULL,
    @DepartmentId     BIGINT,
    @ProgramId        BIGINT        = NULL,
    @CourseCode       NVARCHAR(32),
    @CourseTitle      NVARCHAR(200),
    @CourseType       NVARCHAR(24),
    @SemesterNumber   INT,
    @Credits          DECIMAL(4, 2),
    @MaxInternalMarks INT           = 40,
    @MaxExternalMarks INT           = 60,
    @IsActive         BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @CourseId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [CourseId]
        FROM [mst].[Courses]
        WHERE [CourseCode] = @CourseCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[Courses]
        (
            [DepartmentId],
            [ProgramId],
            [CourseCode],
            [CourseTitle],
            [CourseType],
            [SemesterNumber],
            [Credits],
            [MaxInternalMarks],
            [MaxExternalMarks],
            [IsActive],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @DepartmentId,
            @ProgramId,
            @CourseCode,
            @CourseTitle,
            @CourseType,
            @SemesterNumber,
            @Credits,
            @MaxInternalMarks,
            @MaxExternalMarks,
            @IsActive,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[Courses]
        SET
            [DepartmentId]     = @DepartmentId,
            [ProgramId]        = @ProgramId,
            [CourseCode]       = @CourseCode,
            [CourseTitle]      = @CourseTitle,
            [CourseType]       = @CourseType,
            [SemesterNumber]   = @SemesterNumber,
            [Credits]          = @Credits,
            [MaxInternalMarks] = @MaxInternalMarks,
            [MaxExternalMarks] = @MaxExternalMarks,
            [IsActive]         = @IsActive,
            [UpdatedAtUtc]     = SYSUTCDATETIME()
        WHERE [CourseId] = @TargetId;
    END

    SELECT @TargetId AS [CourseId];
END;
GO
