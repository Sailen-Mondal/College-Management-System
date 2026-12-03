-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists helpdesk/grievance tickets with role/ownership/department scoping and filters (FR-COM-04).

CREATE PROCEDURE [comm].[usp_COM_HelpdeskTicket_List]
    @Status            NVARCHAR(24)  = NULL,
    @Category          NVARCHAR(40)  = NULL,
    @Priority          NVARCHAR(20)  = NULL,
    @DepartmentId      BIGINT        = NULL,
    @RaisedByUserId    BIGINT        = NULL,
    @AssignedToUserId  BIGINT        = NULL,
    @ScopeUserId       BIGINT        = NULL,
    @ScopeDepartmentId BIGINT        = NULL,
    @ActorUserId       BIGINT        = NULL,
    @SearchTerm        NVARCHAR(150) = NULL,
    @MaxRows           INT           = 100
AS
BEGIN
    SET NOCOUNT ON;

    IF @MaxRows IS NULL OR @MaxRows < 1 SET @MaxRows = 100;
    IF @MaxRows > 500 SET @MaxRows = 500;

    DECLARE @TrimmedSearch NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@SearchTerm)), N'');

    SELECT TOP (@MaxRows)
        t.[TicketId],
        t.[TicketNumber],
        t.[RaisedByUserId],
        t.[RaisedByName],
        t.[RaisedByRole],
        t.[DepartmentId],
        d.[DepartmentCode],
        d.[DepartmentName],
        t.[Category],
        t.[Priority],
        t.[Subject],
        t.[Description],
        t.[Status],
        t.[AssignedToUserId],
        t.[AssignedToName],
        t.[ResolutionNotes],
        t.[ResolvedAtUtc],
        t.[ClosedAtUtc],
        t.[CreatedAtUtc],
        t.[UpdatedAtUtc],
        (
            SELECT COUNT(1)
            FROM [comm].[HelpdeskTicketComments] AS c
            WHERE c.[TicketId] = t.[TicketId]
              AND (@ScopeUserId IS NULL OR c.[IsInternalNote] = 0)
        ) AS [CommentCount]
    FROM [comm].[HelpdeskTickets] AS t
    LEFT JOIN [mst].[Departments] AS d ON d.[DepartmentId] = t.[DepartmentId]
    WHERE (@Status IS NULL OR t.[Status] = @Status)
      AND (@Category IS NULL OR t.[Category] = @Category)
      AND (@Priority IS NULL OR t.[Priority] = @Priority)
      AND (@DepartmentId IS NULL OR t.[DepartmentId] = @DepartmentId)
      AND (@RaisedByUserId IS NULL OR t.[RaisedByUserId] = @RaisedByUserId)
      AND (@AssignedToUserId IS NULL OR t.[AssignedToUserId] = @AssignedToUserId)
      AND (@ScopeUserId IS NULL OR t.[RaisedByUserId] = @ScopeUserId OR t.[AssignedToUserId] = @ScopeUserId)
      AND (
          @ScopeDepartmentId IS NULL
          OR t.[DepartmentId] = @ScopeDepartmentId
          OR (@ActorUserId IS NOT NULL AND (t.[RaisedByUserId] = @ActorUserId OR t.[AssignedToUserId] = @ActorUserId))
      )
      AND (
          @TrimmedSearch IS NULL
          OR t.[TicketNumber] LIKE CONCAT(N'%', @TrimmedSearch, N'%')
          OR t.[Subject] LIKE CONCAT(N'%', @TrimmedSearch, N'%')
          OR t.[RaisedByName] LIKE CONCAT(N'%', @TrimmedSearch, N'%')
      )
    ORDER BY
        CASE t.[Status]
            WHEN N'Open' THEN 1
            WHEN N'Reopened' THEN 2
            WHEN N'InProgress' THEN 3
            WHEN N'AwaitingInfo' THEN 4
            WHEN N'Resolved' THEN 5
            ELSE 6
        END ASC,
        t.[UpdatedAtUtc] DESC,
        t.[TicketId] DESC;
END;
GO
