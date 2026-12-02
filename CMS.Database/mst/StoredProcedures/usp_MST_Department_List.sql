-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists departments with optional active and search filters (FR-MST-02).

CREATE PROCEDURE [mst].[usp_MST_Department_List]
    @ActiveOnly BIT           = NULL,
    @SearchTerm NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [DepartmentId],
        [DepartmentCode],
        [DepartmentName],
        [ShortName],
        [IsAcademic],
        [IsActive],
        [CreatedAtUtc],
        [UpdatedAtUtc]
    FROM [mst].[Departments]
    WHERE (@ActiveOnly IS NULL OR [IsActive] = @ActiveOnly)
      AND (
            @SearchTerm IS NULL
            OR [DepartmentCode] LIKE N'%' + @SearchTerm + N'%'
            OR [DepartmentName] LIKE N'%' + @SearchTerm + N'%'
          )
    ORDER BY [DepartmentName] ASC;
END;
GO
