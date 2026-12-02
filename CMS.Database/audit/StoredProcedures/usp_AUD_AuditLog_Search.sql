-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Searches [audit].[AuditLog] with optional partition-aligned date range filters and pagination.

CREATE PROCEDURE [audit].[usp_AUD_AuditLog_Search]
    @ModuleCode    NVARCHAR(32)  = NULL,
    @EntityName    NVARCHAR(128) = NULL,
    @EntityId      NVARCHAR(64)  = NULL,
    @Action        NVARCHAR(32)  = NULL,
    @UserId        BIGINT        = NULL,
    @FromUtc       DATETIME2(7)  = NULL,
    @ToUtc         DATETIME2(7)  = NULL,
    @PageNumber    INT           = 1,
    @PageSize      INT           = 25,
    @SearchTerm    NVARCHAR(150) = NULL,
    @CorrelationId NVARCHAR(64)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @PageNumber IS NULL OR @PageNumber < 1 SET @PageNumber = 1;
    IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 25;
    IF @PageSize > 200 SET @PageSize = 200;

    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;

    SELECT
        [AuditLogId],
        [ModuleCode],
        [EntityName],
        [EntityId],
        [Action],
        [UserId],
        [UserName],
        [UserRole],
        [OldValuesJson],
        [NewValuesJson],
        [IpAddress],
        [CorrelationId],
        [IsPiiScrubbed],
        [CreatedAtUtc]
    FROM [audit].[AuditLog]
    WHERE (@ModuleCode IS NULL OR [ModuleCode] = @ModuleCode)
      AND (@EntityName IS NULL OR [EntityName] = @EntityName)
      AND (@EntityId IS NULL OR [EntityId] = @EntityId)
      AND (@Action IS NULL OR [Action] = @Action)
      AND (@UserId IS NULL OR [UserId] = @UserId)
      AND (@FromUtc IS NULL OR [CreatedAtUtc] >= @FromUtc)
      AND (@ToUtc IS NULL OR [CreatedAtUtc] <= @ToUtc)
      AND (@CorrelationId IS NULL OR [CorrelationId] = @CorrelationId)
      AND (
            @SearchTerm IS NULL
            OR [UserName] LIKE N'%' + @SearchTerm + N'%'
            OR [EntityName] LIKE N'%' + @SearchTerm + N'%'
            OR [EntityId] LIKE N'%' + @SearchTerm + N'%'
            OR [CorrelationId] LIKE N'%' + @SearchTerm + N'%'
          )
    ORDER BY [CreatedAtUtc] DESC, [AuditLogId] DESC
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);

    SELECT COUNT_BIG(1) AS [TotalCount]
    FROM [audit].[AuditLog]
    WHERE (@ModuleCode IS NULL OR [ModuleCode] = @ModuleCode)
      AND (@EntityName IS NULL OR [EntityName] = @EntityName)
      AND (@EntityId IS NULL OR [EntityId] = @EntityId)
      AND (@Action IS NULL OR [Action] = @Action)
      AND (@UserId IS NULL OR [UserId] = @UserId)
      AND (@FromUtc IS NULL OR [CreatedAtUtc] >= @FromUtc)
      AND (@ToUtc IS NULL OR [CreatedAtUtc] <= @ToUtc)
      AND (@CorrelationId IS NULL OR [CorrelationId] = @CorrelationId)
      AND (
            @SearchTerm IS NULL
            OR [UserName] LIKE N'%' + @SearchTerm + N'%'
            OR [EntityName] LIKE N'%' + @SearchTerm + N'%'
            OR [EntityId] LIKE N'%' + @SearchTerm + N'%'
            OR [CorrelationId] LIKE N'%' + @SearchTerm + N'%'
          )
    OPTION (RECOMPILE);
END;
GO
