-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Returns unread in-app notification count for the Notification Bell badge (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_InAppNotification_GetUnreadCount]
    @UserId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT COUNT(1) AS [UnreadCount]
    FROM [comm].[InAppNotifications]
    WHERE [UserId] = @UserId
      AND [IsRead] = 0;
END;
GO
