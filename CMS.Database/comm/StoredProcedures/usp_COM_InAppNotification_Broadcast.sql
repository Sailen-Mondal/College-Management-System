-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Broadcasts an in-app notification to all active users matching a role code (or ALL) and optional department (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_InAppNotification_Broadcast]
    @TargetRoleCode NVARCHAR(64)   = N'ALL',
    @DepartmentId   BIGINT         = NULL,
    @Title          NVARCHAR(200),
    @Message        NVARCHAR(1000),
    @Category       NVARCHAR(40)   = N'Notice',
    @LinkUrl        NVARCHAR(300)  = NULL,
    @CorrelationId  NVARCHAR(64)   = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveRole NVARCHAR(64) = COALESCE(NULLIF(UPPER(LTRIM(RTRIM(@TargetRoleCode))), N''), N'ALL');
    DECLARE @EffectiveCategory NVARCHAR(40) = COALESCE(NULLIF(LTRIM(RTRIM(@Category)), N''), N'Notice');
    DECLARE @TrimmedLink NVARCHAR(300) = NULLIF(LTRIM(RTRIM(@LinkUrl)), N'');
    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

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
    SELECT DISTINCT
        u.[UserId],
        NULL,
        @Title,
        @Message,
        @EffectiveCategory,
        @TrimmedLink,
        0,
        @CorrelationId,
        @NowUtc
    FROM [auth].[Users] AS u
    WHERE u.[IsActive] = 1
      AND (@DepartmentId IS NULL OR u.[DepartmentId] IS NULL OR u.[DepartmentId] = @DepartmentId)
      AND (
          @EffectiveRole = N'ALL'
          OR EXISTS (
              SELECT 1
              FROM [auth].[UserRoles] AS ur
              INNER JOIN [auth].[Roles] AS r ON r.[RoleId] = ur.[RoleId]
              WHERE ur.[UserId] = u.[UserId]
                AND r.[IsActive] = 1
                AND UPPER(r.[RoleCode]) = @EffectiveRole
          )
      );

    SELECT @@ROWCOUNT AS [CreatedCount];
END;
GO
