-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Marks one specific notification or all unread notifications as read for the owning user (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_InAppNotification_MarkRead]
    @UserId              BIGINT,
    @InAppNotificationId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    IF @InAppNotificationId IS NOT NULL
    BEGIN
        UPDATE [comm].[InAppNotifications]
        SET
            [IsRead]    = 1,
            [ReadAtUtc] = COALESCE([ReadAtUtc], @NowUtc)
        WHERE [InAppNotificationId] = @InAppNotificationId
          AND [UserId] = @UserId;
    END
    ELSE
    BEGIN
        UPDATE [comm].[InAppNotifications]
        SET
            [IsRead]    = 1,
            [ReadAtUtc] = COALESCE([ReadAtUtc], @NowUtc)
        WHERE [UserId] = @UserId
          AND [IsRead] = 0;
    END;

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
