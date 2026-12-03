-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Updates the status (Scheduled, Completed, Cancelled) of an academic calendar event (FR-COM-03).

CREATE PROCEDURE [comm].[usp_COM_AcademicEvent_UpdateStatus]
    @AcademicEventId BIGINT,
    @NewStatus       NVARCHAR(24)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @NewStatus NOT IN (N'Scheduled', N'Completed', N'Cancelled')
    BEGIN
        THROW 50035, N'Unsupported academic event status.', 1;
    END;

    UPDATE [comm].[AcademicEvents]
    SET
        [Status]       = @NewStatus,
        [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [AcademicEventId] = @AcademicEventId;

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
