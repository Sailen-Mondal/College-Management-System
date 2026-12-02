-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists courses and subjects with department, program, semester, and active filters (FR-MST-02).

CREATE PROCEDURE [mst].[usp_MST_Course_List]
    @DepartmentId   BIGINT        = NULL,
    @ProgramId      BIGINT        = NULL,
    @SemesterNumber INT           = NULL,
    @ActiveOnly     BIT           = NULL,
    @SearchTerm     NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.[CourseId],
        c.[DepartmentId],
        d.[DepartmentCode],
        c.[ProgramId],
        p.[ProgramCode],
        c.[CourseCode],
        c.[CourseTitle],
        c.[CourseType],
        c.[SemesterNumber],
        c.[Credits],
        c.[MaxInternalMarks],
        c.[MaxExternalMarks],
        c.[IsActive]
    FROM [mst].[Courses] AS c
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = c.[DepartmentId]
    LEFT JOIN [mst].[Programs] AS p ON p.[ProgramId] = c.[ProgramId]
    WHERE (@DepartmentId IS NULL OR c.[DepartmentId] = @DepartmentId)
      AND (@ProgramId IS NULL OR c.[ProgramId] = @ProgramId)
      AND (@SemesterNumber IS NULL OR c.[SemesterNumber] = @SemesterNumber)
      AND (@ActiveOnly IS NULL OR c.[IsActive] = @ActiveOnly)
      AND (
            @SearchTerm IS NULL
            OR c.[CourseCode] LIKE N'%' + @SearchTerm + N'%'
            OR c.[CourseTitle] LIKE N'%' + @SearchTerm + N'%'
          )
    ORDER BY c.[SemesterNumber] ASC, c.[CourseCode] ASC;
END;
GO
