-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a faculty/staff profile by FacultyId or unique EmployeeCode (FR-FAC-01).

CREATE PROCEDURE [fac].[usp_FAC_FacultyProfile_Upsert]
    @FacultyId        BIGINT        = NULL,
    @UserId           BIGINT        = NULL,
    @DepartmentId     BIGINT,
    @EmployeeCode     NVARCHAR(32),
    @FirstName        NVARCHAR(80),
    @LastName         NVARCHAR(80)  = NULL,
    @Email            NVARCHAR(256),
    @Phone            NVARCHAR(24)  = NULL,
    @Gender           NVARCHAR(20)  = NULL,
    @DateOfBirth      DATE          = NULL,
    @DateOfJoining    DATE,
    @Designation      NVARCHAR(80),
    @EmploymentType   NVARCHAR(32)  = N'Permanent',
    @Qualification    NVARCHAR(200),
    @Specialization   NVARCHAR(200) = NULL,
    @ExperienceYears  DECIMAL(4, 1) = 0.0,
    @MaxWeeklyHours   INT           = 18,
    @IsHod            BIT           = 0,
    @EmploymentStatus NVARCHAR(24)  = N'Active',
    @OfficeRoom       NVARCHAR(64)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [mst].[Departments] WHERE [DepartmentId] = @DepartmentId)
    BEGIN
        THROW 50001, N'Target department does not exist.', 1;
    END;

    DECLARE @FullName NVARCHAR(200) = LTRIM(RTRIM(
        CONCAT(@FirstName, CASE WHEN @LastName IS NOT NULL AND LTRIM(RTRIM(@LastName)) <> N'' THEN N' ' + LTRIM(RTRIM(@LastName)) ELSE N'' END)
    ));

    DECLARE @TargetId BIGINT = @FacultyId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [FacultyId]
        FROM [fac].[FacultyProfiles]
        WHERE [EmployeeCode] = @EmployeeCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [fac].[FacultyProfiles]
        (
            [UserId],
            [DepartmentId],
            [EmployeeCode],
            [FirstName],
            [LastName],
            [FullName],
            [Email],
            [Phone],
            [Gender],
            [DateOfBirth],
            [DateOfJoining],
            [Designation],
            [EmploymentType],
            [Qualification],
            [Specialization],
            [ExperienceYears],
            [MaxWeeklyHours],
            [IsHod],
            [EmploymentStatus],
            [OfficeRoom],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @UserId,
            @DepartmentId,
            @EmployeeCode,
            @FirstName,
            @LastName,
            @FullName,
            @Email,
            @Phone,
            @Gender,
            @DateOfBirth,
            @DateOfJoining,
            @Designation,
            @EmploymentType,
            @Qualification,
            @Specialization,
            @ExperienceYears,
            @MaxWeeklyHours,
            @IsHod,
            @EmploymentStatus,
            @OfficeRoom,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [fac].[FacultyProfiles]
        SET
            [UserId]           = COALESCE(@UserId, [UserId]),
            [DepartmentId]     = @DepartmentId,
            [EmployeeCode]     = @EmployeeCode,
            [FirstName]        = @FirstName,
            [LastName]         = @LastName,
            [FullName]         = @FullName,
            [Email]            = @Email,
            [Phone]            = @Phone,
            [Gender]           = @Gender,
            [DateOfBirth]      = @DateOfBirth,
            [DateOfJoining]    = @DateOfJoining,
            [Designation]      = @Designation,
            [EmploymentType]   = @EmploymentType,
            [Qualification]    = @Qualification,
            [Specialization]   = @Specialization,
            [ExperienceYears]  = @ExperienceYears,
            [MaxWeeklyHours]   = @MaxWeeklyHours,
            [IsHod]            = @IsHod,
            [EmploymentStatus] = @EmploymentStatus,
            [OfficeRoom]       = @OfficeRoom,
            [UpdatedAtUtc]     = SYSUTCDATETIME()
        WHERE [FacultyId] = @TargetId;
    END

    SELECT @TargetId AS [FacultyId];
END;
GO
