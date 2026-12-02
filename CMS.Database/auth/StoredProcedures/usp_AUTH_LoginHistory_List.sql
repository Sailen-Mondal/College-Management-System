-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Queries paginated login history filtered by UserId, username, outcome, and UTC date range (FR-AUTH-08).

CREATE PROCEDURE [auth].[usp_AUTH_LoginHistory_List]
    @UserId            BIGINT        = NULL,
    @UsernameAttempted NVARCHAR(150) = NULL,
    @IsSuccess         BIT           = NULL,
    @FromUtc           DATETIME2(3)  = NULL,
    @ToUtc             DATETIME2(3)  = NULL,
    @PageNumber        INT           = 1,
    @PageSize          INT           = 25
AS
BEGIN
    SET NOCOUNT ON;

    IF @PageNumber IS NULL OR @PageNumber < 1 SET @PageNumber = 1;
    IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 25;
    IF @PageSize > 200 SET @PageSize = 200;

    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;

    SELECT
        [LoginHistoryId],
        [UserId],
        [UsernameAttempted],
        [IsSuccess],
        [FailureReason],
        [IpAddress],
        [UserAgent],
        [OccurredAtUtc]
    FROM [auth].[LoginHistory]
    WHERE (@UserId IS NULL OR [UserId] = @UserId)
      AND (@UsernameAttempted IS NULL OR [UsernameAttempted] LIKE N'%' + @UsernameAttempted + N'%')
      AND (@IsSuccess IS NULL OR [IsSuccess] = @IsSuccess)
      AND (@FromUtc IS NULL OR [OccurredAtUtc] >= @FromUtc)
      AND (@ToUtc IS NULL OR [OccurredAtUtc] <= @ToUtc)
    ORDER BY [OccurredAtUtc] DESC, [LoginHistoryId] DESC
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);

    SELECT COUNT_BIG(1) AS [TotalCount]
    FROM [auth].[LoginHistory]
    WHERE (@UserId IS NULL OR [UserId] = @UserId)
      AND (@UsernameAttempted IS NULL OR [UsernameAttempted] LIKE N'%' + @UsernameAttempted + N'%')
      AND (@IsSuccess IS NULL OR [IsSuccess] = @IsSuccess)
      AND (@FromUtc IS NULL OR [OccurredAtUtc] >= @FromUtc)
      AND (@ToUtc IS NULL OR [OccurredAtUtc] <= @ToUtc)
    OPTION (RECOMPILE);
END;
GO
