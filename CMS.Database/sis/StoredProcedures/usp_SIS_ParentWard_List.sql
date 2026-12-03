-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists parent-student ward mappings for multi-ward Portal & SIS access (FR-POR-03).

CREATE PROCEDURE [sis].[usp_SIS_ParentWard_List]
    @ParentUserId BIGINT = NULL,
    @StudentId    BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        pm.[ParentMapId],
        pm.[ParentUserId],
        pm.[StudentId],
        s.[EnrolmentNo],
        s.[FullName] AS [StudentName],
        p.[ProgramCode],
        s.[CurrentSemester],
        pm.[Relationship],
        pm.[IsPrimary]
    FROM [sis].[ParentStudentMap] AS pm
    INNER JOIN [sis].[Students] AS s ON s.[StudentId] = pm.[StudentId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = s.[ProgramId]
    WHERE (@ParentUserId IS NULL OR pm.[ParentUserId] = @ParentUserId)
      AND (@StudentId IS NULL OR pm.[StudentId] = @StudentId)
    ORDER BY pm.[IsPrimary] DESC, s.[EnrolmentNo] ASC;
END;
GO
