-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Tracks issued ID cards, Bonafide, Transfer, and Character certificates (FR-STU-05, FR-POR-02).

CREATE TABLE [sis].[CertificateRequests]
(
    [CertificateId]   BIGINT        IDENTITY(1, 1) NOT NULL,
    [StudentId]       BIGINT        NOT NULL,
    [CertificateType] NVARCHAR(24)  NOT NULL,
    [CertificateNo]   NVARCHAR(40)  NOT NULL,
    [Purpose]         NVARCHAR(250) NULL,
    [Status]          NVARCHAR(24)  NOT NULL CONSTRAINT [DF_sis_Cert_Status] DEFAULT (N'Issued'),
    [IssuedByUserId]  BIGINT        NULL,
    [IssuedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_sis_Cert_IssuedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_sis_CertificateRequests] PRIMARY KEY CLUSTERED ([CertificateId] ASC),
    CONSTRAINT [UQ_sis_CertificateRequests_No] UNIQUE ([CertificateNo]),
    CONSTRAINT [FK_sis_Cert_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId]),
    CONSTRAINT [CK_sis_Cert_Type] CHECK ([CertificateType] IN (N'IDCard', N'Bonafide', N'Transfer', N'Character')),
    CONSTRAINT [CK_sis_Cert_Status] CHECK ([Status] IN (N'Pending', N'Issued', N'Rejected'))
);
GO
