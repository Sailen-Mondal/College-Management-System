-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists notices with status, category, expiry, search, and audience target filtering (FR-COM-01).

CREATE PROCEDURE [comm].[usp_COM_Notice_List]
    @Status           NVARCHAR(24)  = NULL,
    @Category         NVARCHAR(40)  = NULL,
    @Priority         NVARCHAR(20)  = NULL,
    @AcademicYearId   BIGINT        = NULL,
    @RoleCodesCsv     NVARCHAR(500) = NULL,
    @DepartmentId     BIGINT        = NULL,
    @ProgramId        BIGINT        = NULL,
    @BatchLabel       NVARCHAR(64)  = NULL,
    @MatchTargetsOnly BIT           = 0,
    @IncludeExpired   BIT           = 0,
    @SearchTerm       NVARCHAR(150) = NULL,
    @MaxRows          INT           = 100
AS
BEGIN
    SET NOCOUNT ON;

    IF @MaxRows IS NULL OR @MaxRows < 1 SET @MaxRows = 100;
    IF @MaxRows > 500 SET @MaxRows = 500;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @TrimmedSearch NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@SearchTerm)), N'');
    DECLARE @TrimmedRoles NVARCHAR(500) = NULLIF(LTRIM(RTRIM(@RoleCodesCsv)), N'');
    DECLARE @TrimmedBatch NVARCHAR(64) = NULLIF(LTRIM(RTRIM(@BatchLabel)), N'');

    SELECT TOP (@MaxRows)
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
    WHERE (@Status IS NULL OR n.[Status] = @Status)
      AND (@Category IS NULL OR n.[Category] = @Category)
      AND (@Priority IS NULL OR n.[Priority] = @Priority)
      AND (@AcademicYearId IS NULL OR n.[AcademicYearId] = @AcademicYearId)
      AND (@IncludeExpired = 1 OR n.[ExpiresAtUtc] IS NULL OR n.[ExpiresAtUtc] >= @NowUtc)
      AND (
          @TrimmedSearch IS NULL
          OR n.[Title] LIKE CONCAT(N'%', @TrimmedSearch, N'%')
          OR n.[NoticeNumber] LIKE CONCAT(N'%', @TrimmedSearch, N'%')
          OR COALESCE(n.[Summary], N'') LIKE CONCAT(N'%', @TrimmedSearch, N'%')
      )
      AND (
          (
              @MatchTargetsOnly = 1
              AND (
                  NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] AS nt0 WHERE nt0.[NoticeId] = n.[NoticeId])
                  OR EXISTS (
                      SELECT 1
                      FROM [comm].[NoticeTargets] AS nt
                      WHERE nt.[NoticeId] = n.[NoticeId]
                        AND (
                            nt.[TargetRoleCode] IS NULL
                            OR UPPER(nt.[TargetRoleCode]) = N'ALL'
                            OR (
                                @TrimmedRoles IS NOT NULL
                                AND EXISTS (
                                    SELECT 1
                                    FROM STRING_SPLIT(@TrimmedRoles, N',') AS r
                                    WHERE UPPER(LTRIM(RTRIM(r.[value]))) = UPPER(nt.[TargetRoleCode])
                                )
                            )
                        )
                        AND (nt.[DepartmentId] IS NULL OR @DepartmentId IS NULL OR nt.[DepartmentId] = @DepartmentId)
                        AND (nt.[ProgramId] IS NULL OR @ProgramId IS NULL OR nt.[ProgramId] = @ProgramId)
                        AND (nt.[BatchLabel] IS NULL OR @TrimmedBatch IS NULL OR UPPER(nt.[BatchLabel]) = UPPER(@TrimmedBatch))
                  )
              )
          )
          OR
          (
              @MatchTargetsOnly = 0
              AND (
                  @TrimmedRoles IS NULL
                  OR NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] AS nt0 WHERE nt0.[NoticeId] = n.[NoticeId])
                  OR EXISTS (
                      SELECT 1
                      FROM [comm].[NoticeTargets] AS nt
                      WHERE nt.[NoticeId] = n.[NoticeId]
                        AND (
                            nt.[TargetRoleCode] IS NULL
                            OR UPPER(nt.[TargetRoleCode]) = N'ALL'
                            OR EXISTS (
                                SELECT 1
                                FROM STRING_SPLIT(@TrimmedRoles, N',') AS r
                                WHERE UPPER(LTRIM(RTRIM(r.[value]))) = UPPER(nt.[TargetRoleCode])
                            )
                        )
                  )
              )
              AND (
                  @DepartmentId IS NULL
                  OR NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] AS nt0 WHERE nt0.[NoticeId] = n.[NoticeId])
                  OR EXISTS (
                      SELECT 1
                      FROM [comm].[NoticeTargets] AS nt
                      WHERE nt.[NoticeId] = n.[NoticeId]
                        AND (nt.[DepartmentId] IS NULL OR nt.[DepartmentId] = @DepartmentId)
                  )
              )
              AND (
                  @ProgramId IS NULL
                  OR NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] AS nt0 WHERE nt0.[NoticeId] = n.[NoticeId])
                  OR EXISTS (
                      SELECT 1
                      FROM [comm].[NoticeTargets] AS nt
                      WHERE nt.[NoticeId] = n.[NoticeId]
                        AND (nt.[ProgramId] IS NULL OR nt.[ProgramId] = @ProgramId)
                  )
              )
              AND (
                  @TrimmedBatch IS NULL
                  OR NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] AS nt0 WHERE nt0.[NoticeId] = n.[NoticeId])
                  OR EXISTS (
                      SELECT 1
                      FROM [comm].[NoticeTargets] AS nt
                      WHERE nt.[NoticeId] = n.[NoticeId]
                        AND (nt.[BatchLabel] IS NULL OR UPPER(nt.[BatchLabel]) = UPPER(@TrimmedBatch))
                  )
              )
          )
      )
    ORDER BY n.[IsPinned] DESC, COALESCE(n.[PublishedAtUtc], n.[CreatedAtUtc]) DESC, n.[NoticeId] DESC;
END;
GO
