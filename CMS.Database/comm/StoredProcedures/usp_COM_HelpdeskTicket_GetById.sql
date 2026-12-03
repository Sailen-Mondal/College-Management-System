-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Retrieves a single helpdesk ticket by ID along with department metadata (FR-COM-04).

CREATE PROCEDURE [comm].[usp_COM_HelpdeskTicket_GetById]
    @TicketId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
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
        ) AS [CommentCount]
    FROM [comm].[HelpdeskTickets] AS t
    LEFT JOIN [mst].[Departments] AS d ON d.[DepartmentId] = t.[DepartmentId]
    WHERE t.[TicketId] = @TicketId;
END;
GO
