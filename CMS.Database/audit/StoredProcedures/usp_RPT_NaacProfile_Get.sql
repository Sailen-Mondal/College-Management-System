-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Generates program-wise NAAC / AICTE / University regulatory summary report rows (FR-RPT-03).

CREATE PROCEDURE [audit].[usp_RPT_NaacProfile_Get]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.[ProgramCode],
        p.[ProgramName],
        p.[DegreeLevel],
        d.[DepartmentCode],
        (SELECT COUNT(*) FROM [sis].[Students] AS s WHERE s.[ProgramId] = p.[ProgramId] AND s.[Status] = N'Active') AS [EnrolledStudents],
        (SELECT COUNT(*) FROM [fac].[FacultyProfiles] AS f WHERE f.[DepartmentId] = p.[DepartmentId] AND f.[EmploymentStatus] = N'Active') AS [DepartmentFaculty],
        (SELECT COUNT(*) FROM [adm].[Applications] AS a WHERE a.[ProgramId] = p.[ProgramId] AND a.[ScrutinyStatus] = N'Admitted') AS [AdmissionsConverted]
    FROM [mst].[Programs] AS p
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = p.[DepartmentId]
    WHERE p.[IsActive] = 1
    ORDER BY p.[ProgramCode] ASC;
END;
GO
