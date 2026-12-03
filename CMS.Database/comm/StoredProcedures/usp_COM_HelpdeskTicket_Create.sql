-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates a new helpdesk/grievance ticket with deterministic TicketNumber generation (FR-COM-04).

CREATE PROCEDURE [comm].[usp_COM_HelpdeskTicket_Create]
    @RaisedByUserId BIGINT,
    @RaisedByName   NVARCHAR(150),
    @RaisedByRole   NVARCHAR(64),
    @DepartmentId   BIGINT         = NULL,
    @Category       NVARCHAR(40),
    @Priority       NVARCHAR(20)   = N'Medium',
    @Subject        NVARCHAR(200),
    @Description    NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @EffectivePriority NVARCHAR(20) = COALESCE(NULLIF(LTRIM(RTRIM(@Priority)), N''), N'Medium');
    DECLARE @TempNumber NVARCHAR(40) = CONCAT(N'TMP-', CONVERT(NVARCHAR(32), REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N'')));
    DECLARE @TicketId BIGINT;

    BEGIN TRAN;

    INSERT INTO [comm].[HelpdeskTickets]
    (
        [TicketNumber],
        [RaisedByUserId],
        [RaisedByName],
        [RaisedByRole],
        [DepartmentId],
        [Category],
        [Priority],
        [Subject],
        [Description],
        [Status],
        [CreatedAtUtc],
        [UpdatedAtUtc]
    )
    VALUES
    (
        @TempNumber,
        @RaisedByUserId,
        @RaisedByName,
        @RaisedByRole,
        @DepartmentId,
        @Category,
        @EffectivePriority,
        @Subject,
        @Description,
        N'Open',
        @NowUtc,
        @NowUtc
    );

    SET @TicketId = CAST(SCOPE_IDENTITY() AS BIGINT);

    UPDATE [comm].[HelpdeskTickets]
    SET [TicketNumber] = CONCAT(N'HDK-', YEAR(@NowUtc), N'-', RIGHT(CONCAT(N'000000', CAST(@TicketId AS NVARCHAR(12))), 6))
    WHERE [TicketId] = @TicketId;

    COMMIT TRAN;

    SELECT @TicketId AS [TicketId];
END;
GO
