-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Updates helpdesk ticket lifecycle status, assignee, and resolution notes atomically (FR-COM-04).

CREATE PROCEDURE [comm].[usp_COM_HelpdeskTicket_UpdateStatus]
    @TicketId         BIGINT,
    @NewStatus        NVARCHAR(24),
    @AssignedToUserId BIGINT         = NULL,
    @AssignedToName   NVARCHAR(150)  = NULL,
    @ResolutionNotes  NVARCHAR(1000) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @NewStatus NOT IN (N'Open', N'InProgress', N'AwaitingInfo', N'Resolved', N'Closed', N'Reopened')
    BEGIN
        THROW 50036, N'Unsupported helpdesk ticket status.', 1;
    END;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @EffectiveAssignedName NVARCHAR(150) = NULLIF(LTRIM(RTRIM(@AssignedToName)), N'');

    IF @AssignedToUserId IS NOT NULL AND @EffectiveAssignedName IS NULL
    BEGIN
        SELECT @EffectiveAssignedName = u.[FullName]
        FROM [auth].[Users] AS u
        WHERE u.[UserId] = @AssignedToUserId;
    END;

    UPDATE [comm].[HelpdeskTickets]
    SET
        [Status]           = @NewStatus,
        [AssignedToUserId] = COALESCE(@AssignedToUserId, [AssignedToUserId]),
        [AssignedToName]   = COALESCE(@EffectiveAssignedName, [AssignedToName]),
        [ResolutionNotes]  = COALESCE(NULLIF(LTRIM(RTRIM(@ResolutionNotes)), N''), [ResolutionNotes]),
        [ResolvedAtUtc]    = CASE
                                 WHEN @NewStatus = N'Resolved' THEN COALESCE([ResolvedAtUtc], @NowUtc)
                                 WHEN @NewStatus = N'Reopened' THEN NULL
                                 ELSE [ResolvedAtUtc]
                             END,
        [ClosedAtUtc]      = CASE
                                 WHEN @NewStatus = N'Closed' THEN COALESCE([ClosedAtUtc], @NowUtc)
                                 WHEN @NewStatus = N'Reopened' THEN NULL
                                 ELSE [ClosedAtUtc]
                             END,
        [UpdatedAtUtc]     = @NowUtc
    WHERE [TicketId] = @TicketId;

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
