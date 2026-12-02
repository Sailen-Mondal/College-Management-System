-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Inserts an immutable entity audit entry into [audit].[AuditLog] and returns the generated AuditLogId.

CREATE PROCEDURE [audit].[usp_AUD_AuditLog_Insert]
    @ModuleCode    NVARCHAR(32),
    @EntityName    NVARCHAR(128),
    @EntityId      NVARCHAR(64),
    @Action        NVARCHAR(32),
    @UserId        BIGINT         = NULL,
    @UserName      NVARCHAR(150)  = NULL,
    @UserRole      NVARCHAR(64)   = NULL,
    @OldValuesJson NVARCHAR(MAX)  = NULL,
    @NewValuesJson NVARCHAR(MAX)  = NULL,
    @IpAddress     NVARCHAR(45)   = NULL,
    @CorrelationId NVARCHAR(64)   = NULL,
    @CreatedAtUtc  DATETIME2(7)   = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @CreatedAtUtc IS NULL
    BEGIN
        SET @CreatedAtUtc = SYSUTCDATETIME();
    END;

    INSERT INTO [audit].[AuditLog]
    (
        [ModuleCode],
        [EntityName],
        [EntityId],
        [Action],
        [UserId],
        [UserName],
        [UserRole],
        [OldValuesJson],
        [NewValuesJson],
        [IpAddress],
        [CorrelationId],
        [CreatedAtUtc]
    )
    VALUES
    (
        @ModuleCode,
        @EntityName,
        @EntityId,
        @Action,
        @UserId,
        @UserName,
        @UserRole,
        @OldValuesJson,
        @NewValuesJson,
        @IpAddress,
        @CorrelationId,
        @CreatedAtUtc
    );

    SELECT
        CAST(SCOPE_IDENTITY() AS BIGINT) AS [AuditLogId],
        @CreatedAtUtc AS [CreatedAtUtc];
END;
GO
