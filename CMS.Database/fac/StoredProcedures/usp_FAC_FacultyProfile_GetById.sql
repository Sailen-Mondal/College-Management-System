-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Retrieves a single faculty profile by FacultyId or mapped UserId (FR-FAC-01).

CREATE PROCEDURE [fac].[usp_FAC_FacultyProfile_GetById]
    @FacultyId BIGINT = NULL,
    @UserId    BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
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
    WHERE (@FacultyId IS NOT NULL AND f.[FacultyId] = @FacultyId)
       OR (@FacultyId IS NULL AND @UserId IS NOT NULL AND f.[UserId] = @UserId);
END;
GO
