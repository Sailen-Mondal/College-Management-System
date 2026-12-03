-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Retrieves a single notice/circular along with its hydrated targeting rules (FR-COM-01).

CREATE PROCEDURE [comm].[usp_COM_Notice_GetById]
    @NoticeId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        n.[NoticeId],
        n.[NoticeNumber],
        n.[Title],
        n.[Category],
        n.[Priority],
        n.[Summary],
        n.[Body],
        n.[IsPinned],
        n.[Status],
        n.[AcademicYearId],
        ay.[YearCode] AS [AcademicYearCode],
        n.[PublishedAtUtc],
        n.[ExpiresAtUtc],
        n.[CreatedByUserId],
        n.[CreatedByName],
        n.[PublishedByUserId],
        n.[CreatedAtUtc],
        n.[UpdatedAtUtc],
        (
            SELECT
                nt.[NoticeTargetId] AS [noticeTargetId],
                nt.[NoticeId]       AS [noticeId],
                nt.[TargetRoleCode] AS [targetRoleCode],
                nt.[DepartmentId]   AS [departmentId],
                d.[DepartmentCode]  AS [departmentCode],
                nt.[ProgramId]      AS [programId],
                p.[ProgramCode]     AS [programCode],
                nt.[BatchLabel]     AS [batchLabel]
            FROM [comm].[NoticeTargets] AS nt
            LEFT JOIN [mst].[Departments] AS d ON d.[DepartmentId] = nt.[DepartmentId]
            LEFT JOIN [mst].[Programs] AS p ON p.[ProgramId] = nt.[ProgramId]
            WHERE nt.[NoticeId] = n.[NoticeId]
            ORDER BY nt.[NoticeTargetId] ASC
            FOR JSON PATH
        ) AS [TargetsJson]
    FROM [comm].[Notices] AS n
    LEFT JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = n.[AcademicYearId]
    WHERE n.[NoticeId] = @NoticeId;
END;
GO
