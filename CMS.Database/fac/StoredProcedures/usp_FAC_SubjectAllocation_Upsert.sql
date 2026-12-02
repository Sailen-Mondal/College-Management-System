-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Allocates or updates a faculty subject allocation per section/semester while blocking duplicate Primary owners (FR-FAC-02).

CREATE PROCEDURE [fac].[usp_FAC_SubjectAllocation_Upsert]
    @SubjectAllocationId BIGINT        = NULL,
    @FacultyId           BIGINT,
    @CourseId            BIGINT,
    @SectionId           BIGINT,
    @AcademicYearId      BIGINT,
    @SemesterId          BIGINT        = NULL,
    @SemesterNumber      INT,
    @RoleType            NVARCHAR(24)  = N'Primary',
    @WeeklyHours         DECIMAL(4, 1),
    @AllocatedByUserId   BIGINT        = NULL,
    @Remarks             NVARCHAR(300) = NULL,
    @IsActive            BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [fac].[FacultyProfiles] WHERE [FacultyId] = @FacultyId AND [EmploymentStatus] = N'Active')
    BEGIN
        THROW 50011, N'Faculty profile does not exist or is not Active.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [mst].[Courses] WHERE [CourseId] = @CourseId AND [IsActive] = 1)
    BEGIN
        THROW 50012, N'Target course does not exist or is inactive.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [mst].[Sections] WHERE [SectionId] = @SectionId AND [AcademicYearId] = @AcademicYearId AND [IsActive] = 1)
    BEGIN
        THROW 50013, N'Target section does not match academic year or is inactive.', 1;
    END;

    BEGIN TRAN;

    DECLARE @TargetId BIGINT = @SubjectAllocationId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [SubjectAllocationId]
        FROM [fac].[SubjectAllocations] WITH (UPDLOCK, HOLDLOCK)
        WHERE [FacultyId] = @FacultyId
          AND [CourseId] = @CourseId
          AND [SectionId] = @SectionId
          AND [AcademicYearId] = @AcademicYearId
          AND [SemesterNumber] = @SemesterNumber;
    END

    IF @IsActive = 1 AND @RoleType = N'Primary'
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM [fac].[SubjectAllocations] WITH (UPDLOCK, HOLDLOCK)
            WHERE [CourseId] = @CourseId
              AND [SectionId] = @SectionId
              AND [AcademicYearId] = @AcademicYearId
              AND [SemesterNumber] = @SemesterNumber
              AND [RoleType] = N'Primary'
              AND [IsActive] = 1
              AND (@TargetId IS NULL OR [SubjectAllocationId] <> @TargetId)
        )
        BEGIN
            ROLLBACK TRAN;
            THROW 50014, N'An active Primary faculty allocation already exists for this course, section, and semester.', 1;
        END;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [fac].[SubjectAllocations]
        (
            [FacultyId],
            [CourseId],
            [SectionId],
            [AcademicYearId],
            [SemesterId],
            [SemesterNumber],
            [RoleType],
            [WeeklyHours],
            [AllocatedByUserId],
            [Remarks],
            [IsActive],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @FacultyId,
            @CourseId,
            @SectionId,
            @AcademicYearId,
            @SemesterId,
            @SemesterNumber,
            @RoleType,
            @WeeklyHours,
            @AllocatedByUserId,
            @Remarks,
            @IsActive,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [fac].[SubjectAllocations]
        SET
            [FacultyId]         = @FacultyId,
            [CourseId]          = @CourseId,
            [SectionId]         = @SectionId,
            [AcademicYearId]    = @AcademicYearId,
            [SemesterId]        = @SemesterId,
            [SemesterNumber]    = @SemesterNumber,
            [RoleType]          = @RoleType,
            [WeeklyHours]       = @WeeklyHours,
            [AllocatedByUserId] = COALESCE(@AllocatedByUserId, [AllocatedByUserId]),
            [Remarks]           = @Remarks,
            [IsActive]          = @IsActive,
            [UpdatedAtUtc]      = SYSUTCDATETIME()
        WHERE [SubjectAllocationId] = @TargetId;
    END

    COMMIT TRAN;

    SELECT @TargetId AS [SubjectAllocationId];
END;
GO
