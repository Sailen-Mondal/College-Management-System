-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists in-app notifications for a specific authenticated user with unread-only and category filters (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_InAppNotification_ListByUser]
    @UserId     BIGINT,
    @UnreadOnly BIT          = NULL,
    @Category   NVARCHAR(40) = NULL,
    @MaxRows    INT          = 50
AS
BEGIN
    SET NOCOUNT ON;

    IF @MaxRows IS NULL OR @MaxRows < 1 SET @MaxRows = 50;
    IF @MaxRows > 200 SET @MaxRows = 200;

    SELECT TOP (@MaxRows)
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
    WHERE n.[UserId] = @UserId
      AND (@UnreadOnly IS NULL OR (@UnreadOnly = 1 AND n.[IsRead] = 0) OR (@UnreadOnly = 0))
      AND (@Category IS NULL OR n.[Category] = @Category)
    ORDER BY n.[IsRead] ASC, n.[CreatedAtUtc] DESC, n.[InAppNotificationId] DESC;
END;
GO
