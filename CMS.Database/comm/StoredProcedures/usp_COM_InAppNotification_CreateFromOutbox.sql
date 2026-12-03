-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotently materializes an INAPP outbox job into comm.InAppNotifications by UserId, Username, Email, ROLE:X, or ALL (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_InAppNotification_CreateFromOutbox]
    @OutboxJobId   BIGINT         = NULL,
    @Recipient     NVARCHAR(256),
    @Title         NVARCHAR(200),
    @Message       NVARCHAR(1000),
    @Category      NVARCHAR(40)   = N'System',
    @LinkUrl       NVARCHAR(300)  = NULL,
    @CorrelationId NVARCHAR(64)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @OutboxJobId IS NOT NULL
       AND EXISTS (SELECT 1 FROM [comm].[InAppNotifications] WHERE [OutboxJobId] = @OutboxJobId)
    BEGIN
        SELECT 0 AS [CreatedCount];
        RETURN;
    END;

    DECLARE @TrimmedRecipient NVARCHAR(256) = LTRIM(RTRIM(@Recipient));
    DECLARE @UpperRecipient NVARCHAR(256) = UPPER(@TrimmedRecipient);
    DECLARE @EffectiveCategory NVARCHAR(40) = COALESCE(NULLIF(LTRIM(RTRIM(@Category)), N''), N'System');
    DECLARE @TrimmedLink NVARCHAR(300) = NULLIF(LTRIM(RTRIM(@LinkUrl)), N'');
    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @ParsedUserId BIGINT = TRY_CAST(@TrimmedRecipient AS BIGINT);

    IF @UpperRecipient IN (N'ALL', N'BROADCAST')
    BEGIN
        INSERT INTO [comm].[InAppNotifications]
        (
            [UserId], [OutboxJobId], [Title], [Message], [Category], [LinkUrl], [IsRead], [CorrelationId], [CreatedAtUtc]
        )
        SELECT
            u.[UserId], @OutboxJobId, @Title, @Message, @EffectiveCategory, @TrimmedLink, 0, @CorrelationId, @NowUtc
        FROM [auth].[Users] AS u
        WHERE u.[IsActive] = 1;

        SELECT @@ROWCOUNT AS [CreatedCount];
        RETURN;
    END;

    IF @UpperRecipient LIKE N'ROLE:%'
    BEGIN
        DECLARE @RoleCode NVARCHAR(64) = LTRIM(RTRIM(SUBSTRING(@UpperRecipient, 6, 64)));

        INSERT INTO [comm].[InAppNotifications]
        (
            [UserId], [OutboxJobId], [Title], [Message], [Category], [LinkUrl], [IsRead], [CorrelationId], [CreatedAtUtc]
        )
        SELECT DISTINCT
            u.[UserId], @OutboxJobId, @Title, @Message, @EffectiveCategory, @TrimmedLink, 0, @CorrelationId, @NowUtc
        FROM [auth].[Users] AS u
        INNER JOIN [auth].[UserRoles] AS ur ON ur.[UserId] = u.[UserId]
        INNER JOIN [auth].[Roles] AS r ON r.[RoleId] = ur.[RoleId]
        WHERE u.[IsActive] = 1
          AND r.[IsActive] = 1
          AND UPPER(r.[RoleCode]) = @RoleCode;

        SELECT @@ROWCOUNT AS [CreatedCount];
        RETURN;
    END;

    DECLARE @TargetUserId BIGINT = (
        SELECT TOP (1) u.[UserId]
        FROM [auth].[Users] AS u
        WHERE u.[IsActive] = 1
          AND (
              (@ParsedUserId IS NOT NULL AND u.[UserId] = @ParsedUserId)
              OR LOWER(u.[Username]) = LOWER(@TrimmedRecipient)
              OR LOWER(u.[Email]) = LOWER(@TrimmedRecipient)
          )
    );

    IF @TargetUserId IS NULL
    BEGIN
        SELECT 0 AS [CreatedCount];
        RETURN;
    END;

    INSERT INTO [comm].[InAppNotifications]
    (
        [UserId], [OutboxJobId], [Title], [Message], [Category], [LinkUrl], [IsRead], [CorrelationId], [CreatedAtUtc]
    )
    VALUES
    (
        @TargetUserId, @OutboxJobId, @Title, @Message, @EffectiveCategory, @TrimmedLink, 0, @CorrelationId, @NowUtc
    );

    SELECT @@ROWCOUNT AS [CreatedCount];
END;
GO
