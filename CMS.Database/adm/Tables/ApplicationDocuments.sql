-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores verified out-of-web-root document metadata uploaded by applicants (FR-ADM-02).

CREATE TABLE [adm].[ApplicationDocuments]
(
    [DocumentId]       BIGINT        IDENTITY(1, 1) NOT NULL,
    [ApplicationId]    BIGINT        NOT NULL,
    [DocumentType]     NVARCHAR(32)  NOT NULL,
    [OriginalFileName] NVARCHAR(200) NOT NULL,
    [StorageKey]       NVARCHAR(260) NOT NULL,
    [ContentType]      NVARCHAR(100) NOT NULL,
    [SizeBytes]        BIGINT        NOT NULL,
    [Sha256Hex]        NVARCHAR(64)  NOT NULL,
    [ScanStatus]       NVARCHAR(24)  NOT NULL CONSTRAINT [DF_adm_Docs_Scan] DEFAULT (N'Clean'),
    [UploadedAtUtc]    DATETIME2(3)  NOT NULL CONSTRAINT [DF_adm_Docs_UploadedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_adm_ApplicationDocuments] PRIMARY KEY CLUSTERED ([DocumentId] ASC),
    CONSTRAINT [FK_adm_Docs_App] FOREIGN KEY ([ApplicationId]) REFERENCES [adm].[Applications] ([ApplicationId]),
    CONSTRAINT [CK_adm_Docs_Type] CHECK ([DocumentType] IN (N'Photo', N'Marksheet12th', N'IdProof', N'CategoryCert')),
    CONSTRAINT [CK_adm_Docs_Scan] CHECK ([ScanStatus] IN (N'Clean', N'Rejected'))
);
GO
