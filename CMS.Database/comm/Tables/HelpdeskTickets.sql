-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores student, faculty, and parent grievance/helpdesk tickets and resolution lifecycle metadata (FR-COM-04).

CREATE TABLE [comm].[HelpdeskTickets]
(
    [TicketId]         BIGINT         IDENTITY(1, 1) NOT NULL,
    [TicketNumber]     NVARCHAR(40)   NOT NULL,
    [RaisedByUserId]   BIGINT         NOT NULL,
    [RaisedByName]     NVARCHAR(150)  NOT NULL,
    [RaisedByRole]     NVARCHAR(64)   NOT NULL,
    [DepartmentId]     BIGINT         NULL,
    [Category]         NVARCHAR(40)   NOT NULL,
    [Priority]         NVARCHAR(20)   NOT NULL CONSTRAINT [DF_comm_HelpdeskTickets_Priority] DEFAULT (N'Medium'),
    [Subject]          NVARCHAR(200)  NOT NULL,
    [Description]      NVARCHAR(MAX)  NOT NULL,
    [Status]           NVARCHAR(24)   NOT NULL CONSTRAINT [DF_comm_HelpdeskTickets_Status] DEFAULT (N'Open'),
    [AssignedToUserId] BIGINT         NULL,
    [AssignedToName]   NVARCHAR(150)  NULL,
    [ResolutionNotes]  NVARCHAR(1000) NULL,
    [ResolvedAtUtc]    DATETIME2(3)   NULL,
    [ClosedAtUtc]      DATETIME2(3)   NULL,
    [CreatedAtUtc]     DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_HelpdeskTickets_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]     DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_HelpdeskTickets_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_HelpdeskTickets] PRIMARY KEY CLUSTERED ([TicketId] ASC),
    CONSTRAINT [UQ_comm_HelpdeskTickets_Number] UNIQUE NONCLUSTERED ([TicketNumber] ASC),
    CONSTRAINT [FK_comm_HelpdeskTickets_RaisedByUser] FOREIGN KEY ([RaisedByUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_comm_HelpdeskTickets_AssignedToUser] FOREIGN KEY ([AssignedToUserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [FK_comm_HelpdeskTickets_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [CK_comm_HelpdeskTickets_Category] CHECK ([Category] IN (N'Academic', N'Examination', N'Fee', N'Hostel', N'Transport', N'Library', N'ITSupport', N'Grievance', N'General')),
    CONSTRAINT [CK_comm_HelpdeskTickets_Priority] CHECK ([Priority] IN (N'Low', N'Medium', N'High', N'Urgent')),
    CONSTRAINT [CK_comm_HelpdeskTickets_Status] CHECK ([Status] IN (N'Open', N'InProgress', N'AwaitingInfo', N'Resolved', N'Closed', N'Reopened'))
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_HelpdeskTickets_RaisedBy]
    ON [comm].[HelpdeskTickets] ([RaisedByUserId] ASC, [Status] ASC, [CreatedAtUtc] DESC);
GO

CREATE NONCLUSTERED INDEX [IX_comm_HelpdeskTickets_StatusDept]
    ON [comm].[HelpdeskTickets] ([Status] ASC, [DepartmentId] ASC, [CreatedAtUtc] DESC);
GO
