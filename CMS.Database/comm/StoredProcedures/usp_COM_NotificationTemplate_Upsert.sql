-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a notification template by ID or unique TemplateCode (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_NotificationTemplate_Upsert]
    @TemplateId      BIGINT        = NULL,
    @TemplateCode    NVARCHAR(64),
    @TemplateName    NVARCHAR(150),
    @Channel         NVARCHAR(32),
    @SubjectTemplate NVARCHAR(256) = NULL,
    @BodyTemplate    NVARCHAR(MAX),
    @DltTemplateId   NVARCHAR(64)  = NULL,
    @IsActive        BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @TemplateId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [TemplateId]
        FROM [comm].[NotificationTemplates]
        WHERE [TemplateCode] = @TemplateCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [comm].[NotificationTemplates]
        (
            [TemplateCode],
            [TemplateName],
            [Channel],
            [SubjectTemplate],
            [BodyTemplate],
            [DltTemplateId],
            [IsActive],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @TemplateCode,
            @TemplateName,
            @Channel,
            @SubjectTemplate,
            @BodyTemplate,
            @DltTemplateId,
            @IsActive,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [comm].[NotificationTemplates]
        SET
            [TemplateCode]    = @TemplateCode,
            [TemplateName]    = @TemplateName,
            [Channel]         = @Channel,
            [SubjectTemplate] = @SubjectTemplate,
            [BodyTemplate]    = @BodyTemplate,
            [DltTemplateId]   = @DltTemplateId,
            [IsActive]        = @IsActive,
            [UpdatedAtUtc]    = SYSUTCDATETIME()
        WHERE [TemplateId] = @TargetId;
    END

    SELECT @TargetId AS [TemplateId];
END;
GO
