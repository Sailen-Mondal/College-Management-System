-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Retrieves a single active notification template by its unique TemplateCode (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_NotificationTemplate_GetByCode]
    @TemplateCode NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        [TemplateId],
        [TemplateCode],
        [TemplateName],
        [Channel],
        [SubjectTemplate],
        [BodyTemplate],
        [DltTemplateId],
        [IsActive],
        [CreatedAtUtc],
        [UpdatedAtUtc]
    FROM [comm].[NotificationTemplates]
    WHERE [TemplateCode] = @TemplateCode
      AND [IsActive] = 1;
END;
GO
