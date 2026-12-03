-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Appends a public reply or internal staff note to a helpdesk ticket thread (FR-COM-04).

CREATE PROCEDURE [comm].[usp_COM_HelpdeskTicketComment_Add]
    @TicketId       BIGINT,
    @AuthorUserId   BIGINT,
    @AuthorName     NVARCHAR(150),
    @AuthorRole     NVARCHAR(64),
    @CommentText    NVARCHAR(2000),
    @IsInternalNote BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @CommentId BIGINT;

    BEGIN TRAN;

    IF NOT EXISTS (SELECT 1 FROM [comm].[HelpdeskTickets] WITH (UPDLOCK, HOLDLOCK) WHERE [TicketId] = @TicketId)
    BEGIN
        ROLLBACK TRAN;
        THROW 50037, N'Helpdesk ticket was not found.', 1;
    END;

    INSERT INTO [comm].[HelpdeskTicketComments]
    (
        [TicketId],
        [AuthorUserId],
        [AuthorName],
        [AuthorRole],
        [CommentText],
        [IsInternalNote],
        [CreatedAtUtc]
    )
    VALUES
    (
        @TicketId,
        @AuthorUserId,
        @AuthorName,
        @AuthorRole,
        @CommentText,
        @IsInternalNote,
        @NowUtc
    );

    SET @CommentId = CAST(SCOPE_IDENTITY() AS BIGINT);

    UPDATE [comm].[HelpdeskTickets]
    SET [UpdatedAtUtc] = @NowUtc
    WHERE [TicketId] = @TicketId;

    COMMIT TRAN;

    SELECT @CommentId AS [CommentId];
END;
GO
