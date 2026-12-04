-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Records verified out-of-web-root document attachment metadata for an application (FR-ADM-02).

CREATE PROCEDURE [adm].[usp_ADM_Application_AttachDocument]
    @ApplicationId    BIGINT,
    @DocumentType     NVARCHAR(32),
    @OriginalFileName NVARCHAR(200),
    @StorageKey       NVARCHAR(260),
    @ContentType      NVARCHAR(100),
    @SizeBytes        BIGINT,
    @Sha256Hex        NVARCHAR(64),
    @ScanStatus       NVARCHAR(24) = N'Clean'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [adm].[ApplicationDocuments]
    ([ApplicationId], [DocumentType], [OriginalFileName], [StorageKey], [ContentType], [SizeBytes], [Sha256Hex], [ScanStatus])
    VALUES
    (@ApplicationId, @DocumentType, @OriginalFileName, @StorageKey, @ContentType, @SizeBytes, @Sha256Hex, @ScanStatus);

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [DocumentId];
END;
GO
