-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists notification templates optionally filtered by channel and active flag (FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_NotificationTemplate_List]
    @Channel    NVARCHAR(32) = NULL,
    @ActiveOnly BIT          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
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
    WHERE (@Channel IS NULL OR [Channel] = @Channel)
      AND (@ActiveOnly IS NULL OR [IsActive] = @ActiveOnly)
    ORDER BY [TemplateCode] ASC;
END;
GO
