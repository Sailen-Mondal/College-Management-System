-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores student and parent self-service profile update requests requiring admin approval (FR-POR-04).

CREATE TABLE [sis].[ProfileUpdateRequests]
(
    [RequestId]        BIGINT        IDENTITY(1, 1) NOT NULL,
    [StudentId]        BIGINT        NOT NULL,
    [RequestedByUserId] BIGINT       NOT NULL,
    [RequestedMobile]  NVARCHAR(20)  NULL,
    [RequestedEmail]   NVARCHAR(256) NULL,
    [RequestedAddress] NVARCHAR(250) NULL,
    [Reason]           NVARCHAR(300) NOT NULL,
    [Status]           NVARCHAR(24)  NOT NULL CONSTRAINT [DF_sis_ProfileReq_Status] DEFAULT (N'Pending'),
    [ReviewedByUserId] BIGINT        NULL,
    [ReviewerRemarks]  NVARCHAR(250) NULL,
    [ReviewedAtUtc]    DATETIME2(3)  NULL,
    [CreatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_sis_ProfileReq_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_sis_ProfileUpdateRequests] PRIMARY KEY CLUSTERED ([RequestId] ASC),
    CONSTRAINT [FK_sis_ProfileReq_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId]),
    CONSTRAINT [CK_sis_ProfileReq_Status] CHECK ([Status] IN (N'Pending', N'Approved', N'Rejected'))
);
GO
