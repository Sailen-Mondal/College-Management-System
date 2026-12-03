-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists chronological comments for a helpdesk ticket with internal note visibility guard (FR-COM-04).

CREATE PROCEDURE [comm].[usp_COM_HelpdeskTicketComment_List]
    @TicketId        BIGINT,
    @IncludeInternal BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.[CommentId],
        c.[TicketId],
        c.[AuthorUserId],
        c.[AuthorName],
        c.[AuthorRole],
        c.[CommentText],
        c.[IsInternalNote],
        c.[CreatedAtUtc]
    FROM [comm].[HelpdeskTicketComments] AS c
    WHERE c.[TicketId] = @TicketId
      AND (@IncludeInternal = 1 OR c.[IsInternalNote] = 0)
    ORDER BY c.[CreatedAtUtc] ASC, c.[CommentId] ASC;
END;
GO
