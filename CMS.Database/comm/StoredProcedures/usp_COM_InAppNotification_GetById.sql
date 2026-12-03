-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Fetches a single in-app notification row by ID for IDOR ownership verification before marking read (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_InAppNotification_GetById]
    @InAppNotificationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        n.[InAppNotificationId],
        n.[UserId],
        n.[OutboxJobId],
        n.[Title],
        n.[Message],
        n.[Category],
        n.[LinkUrl],
        n.[IsRead],
        n.[ReadAtUtc],
        n.[CorrelationId],
        n.[CreatedAtUtc]
    FROM [comm].[InAppNotifications] AS n
    WHERE n.[InAppNotificationId] = @InAppNotificationId;
END;
GO
