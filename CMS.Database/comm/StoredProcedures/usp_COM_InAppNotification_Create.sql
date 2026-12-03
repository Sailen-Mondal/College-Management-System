-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates a single user-targeted in-app notification row (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_InAppNotification_Create]
    @UserId        BIGINT,
    @OutboxJobId   BIGINT         = NULL,
    @Title         NVARCHAR(200),
    @Message       NVARCHAR(1000),
    @Category      NVARCHAR(40)   = N'System',
    @LinkUrl       NVARCHAR(300)  = NULL,
    @CorrelationId NVARCHAR(64)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [auth].[Users] WHERE [UserId] = @UserId)
    BEGIN
        THROW 50033, N'Target user was not found for in-app notification.', 1;
    END;

    DECLARE @EffectiveCategory NVARCHAR(40) = COALESCE(NULLIF(LTRIM(RTRIM(@Category)), N''), N'System');

    IF @OutboxJobId IS NOT NULL
    BEGIN
        DECLARE @ExistingId BIGINT = (
            SELECT TOP (1) [InAppNotificationId]
            FROM [comm].[InAppNotifications]
            WHERE [OutboxJobId] = @OutboxJobId AND [UserId] = @UserId
        );
        IF @ExistingId IS NOT NULL
        BEGIN
            SELECT @ExistingId AS [InAppNotificationId];
            RETURN;
        END;
    END;

    INSERT INTO [comm].[InAppNotifications]
    (
        [UserId],
        [OutboxJobId],
        [Title],
        [Message],
        [Category],
        [LinkUrl],
        [IsRead],
        [CorrelationId],
        [CreatedAtUtc]
    )
    VALUES
    (
        @UserId,
        @OutboxJobId,
        @Title,
        @Message,
        @EffectiveCategory,
        NULLIF(LTRIM(RTRIM(@LinkUrl)), N''),
        0,
        @CorrelationId,
        SYSUTCDATETIME()
    );

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [InAppNotificationId];
END;
GO
