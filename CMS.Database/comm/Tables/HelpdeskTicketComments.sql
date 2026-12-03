-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores chronological public replies and staff-only internal notes on helpdesk tickets (FR-COM-04).

CREATE TABLE [comm].[HelpdeskTicketComments]
(
    [CommentId]      BIGINT         IDENTITY(1, 1) NOT NULL,
    [TicketId]       BIGINT         NOT NULL,
    [AuthorUserId]   BIGINT         NOT NULL,
    [AuthorName]     NVARCHAR(150)  NOT NULL,
    [AuthorRole]     NVARCHAR(64)   NOT NULL,
    [CommentText]    NVARCHAR(2000) NOT NULL,
    [IsInternalNote] BIT            NOT NULL CONSTRAINT [DF_comm_HelpdeskTicketComments_Internal] DEFAULT (0),
    [CreatedAtUtc]   DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_HelpdeskTicketComments_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_HelpdeskTicketComments] PRIMARY KEY CLUSTERED ([CommentId] ASC),
    CONSTRAINT [FK_comm_HelpdeskTicketComments_Ticket] FOREIGN KEY ([TicketId]) REFERENCES [comm].[HelpdeskTickets] ([TicketId]) ON DELETE CASCADE,
    CONSTRAINT [FK_comm_HelpdeskTicketComments_Author] FOREIGN KEY ([AuthorUserId]) REFERENCES [auth].[Users] ([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_HelpdeskTicketComments_Ticket]
    ON [comm].[HelpdeskTicketComments] ([TicketId] ASC, [CreatedAtUtc] ASC, [CommentId] ASC);
GO
