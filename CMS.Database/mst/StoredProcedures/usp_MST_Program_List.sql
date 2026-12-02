-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists academic programs joined with department details (FR-MST-02).

CREATE PROCEDURE [mst].[usp_MST_Program_List]
    @DepartmentId BIGINT        = NULL,
    @DegreeLevel  NVARCHAR(16)  = NULL,
    @ActiveOnly   BIT           = NULL,
    @SearchTerm   NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.[ProgramId],
        p.[DepartmentId],
        d.[DepartmentCode],
        d.[DepartmentName],
        p.[ProgramCode],
        p.[ProgramName],
        p.[DegreeLevel],
        p.[DurationYears],
        p.[TotalSemesters],
        p.[IntakeCapacity],
        p.[IsActive],
        p.[CreatedAtUtc],
        p.[UpdatedAtUtc]
    FROM [mst].[Programs] AS p
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = p.[DepartmentId]
    WHERE (@DepartmentId IS NULL OR p.[DepartmentId] = @DepartmentId)
      AND (@DegreeLevel IS NULL OR p.[DegreeLevel] = @DegreeLevel)
      AND (@ActiveOnly IS NULL OR p.[IsActive] = @ActiveOnly)
      AND (
            @SearchTerm IS NULL
            OR p.[ProgramCode] LIKE N'%' + @SearchTerm + N'%'
            OR p.[ProgramName] LIKE N'%' + @SearchTerm + N'%'
          )
    ORDER BY p.[ProgramName] ASC;
END;
GO
