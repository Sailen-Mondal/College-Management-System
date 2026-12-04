-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores India DPDP Act 2023 consent ledger, age-18 transitions, and Two-Tier erasure requests (NFR-05, FR-RPT-03).

CREATE TABLE [audit].[DpdpConsentRecords]
(
    [ConsentId]       BIGINT        IDENTITY(1, 1) NOT NULL,
    [StudentId]       BIGINT        NULL,
    [SubjectName]     NVARCHAR(150) NOT NULL,
    [ConsentScope]    NVARCHAR(64)  NOT NULL,
    [IsGranted]       BIT           NOT NULL,
    [IsAdultSelfConsent] BIT        NOT NULL CONSTRAINT [DF_audit_Dpdp_Adult] DEFAULT (1),
    [GuardianName]    NVARCHAR(150) NULL,
    [RecordedAtUtc]   DATETIME2(3)  NOT NULL CONSTRAINT [DF_audit_Dpdp_RecordedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_audit_DpdpConsentRecords] PRIMARY KEY CLUSTERED ([ConsentId] ASC)
);
GO

CREATE TABLE [audit].[DpdpErasureRequests]
(
    [ErasureRequestId] BIGINT        IDENTITY(1, 1) NOT NULL,
    [StudentId]        BIGINT        NOT NULL,
    [EnrolmentNo]      NVARCHAR(32)  NOT NULL,
    [Reason]           NVARCHAR(300) NOT NULL,
    [Status]           NVARCHAR(24)  NOT NULL CONSTRAINT [DF_audit_Erasure_Status] DEFAULT (N'Pending'),
    [ProcessedByUserId] BIGINT       NULL,
    [ProcessedAtUtc]   DATETIME2(3)  NULL,
    [CreatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_audit_Erasure_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_audit_DpdpErasureRequests] PRIMARY KEY CLUSTERED ([ErasureRequestId] ASC),
    CONSTRAINT [CK_audit_Erasure_Status] CHECK ([Status] IN (N'Pending', N'Completed', N'Rejected'))
);
GO
