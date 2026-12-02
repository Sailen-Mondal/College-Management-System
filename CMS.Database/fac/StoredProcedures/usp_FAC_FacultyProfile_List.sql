-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists faculty and staff profiles with department, designation, status, and text search filters (FR-FAC-01).

CREATE PROCEDURE [fac].[usp_FAC_FacultyProfile_List]
    @DepartmentId     BIGINT        = NULL,
    @Designation      NVARCHAR(80)  = NULL,
    @EmploymentStatus NVARCHAR(24)  = NULL,
    @SearchTerm       NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        f.[FacultyId],
        f.[UserId],
        f.[DepartmentId],
        d.[DepartmentCode],
        d.[DepartmentName],
        f.[EmployeeCode],
        f.[FirstName],
        f.[LastName],
        f.[FullName],
        f.[Email],
        f.[Phone],
        f.[Gender],
        f.[DateOfBirth],
        f.[DateOfJoining],
        f.[Designation],
        f.[EmploymentType],
        f.[Qualification],
        f.[Specialization],
        f.[ExperienceYears],
        f.[MaxWeeklyHours],
        f.[IsHod],
        f.[EmploymentStatus],
        f.[OfficeRoom],
        f.[CreatedAtUtc],
        f.[UpdatedAtUtc]
    FROM [fac].[FacultyProfiles] AS f
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    WHERE (@DepartmentId IS NULL OR f.[DepartmentId] = @DepartmentId)
      AND (@Designation IS NULL OR f.[Designation] = @Designation)
      AND (@EmploymentStatus IS NULL OR f.[EmploymentStatus] = @EmploymentStatus)
      AND (
            @SearchTerm IS NULL
            OR f.[EmployeeCode] LIKE N'%' + @SearchTerm + N'%'
            OR f.[FullName] LIKE N'%' + @SearchTerm + N'%'
            OR f.[Email] LIKE N'%' + @SearchTerm + N'%'
            OR f.[Designation] LIKE N'%' + @SearchTerm + N'%'
          )
    ORDER BY d.[DepartmentCode] ASC, f.[IsHod] DESC, f.[FullName] ASC;
END;
GO
