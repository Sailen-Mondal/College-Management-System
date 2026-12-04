-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores fee concessions, scholarships, and waiver approval requests (FR-FEE-03).

CREATE TABLE [fee].[FeeConcessions]
(
    [ConcessionId]     BIGINT         IDENTITY(1, 1) NOT NULL,
    [DemandId]         BIGINT         NOT NULL,
    [StudentId]        BIGINT         NOT NULL,
    [ConcessionType]   NVARCHAR(32)   NOT NULL,
    [AmountInr]        DECIMAL(12, 2) NOT NULL,
    [Reason]           NVARCHAR(300)  NOT NULL,
    [Status]           NVARCHAR(24)   NOT NULL CONSTRAINT [DF_fee_Concessions_Status] DEFAULT (N'Pending'),
    [ReviewedByUserId] BIGINT         NULL,
    [ReviewedAtUtc]    DATETIME2(3)   NULL,
    [CreatedAtUtc]     DATETIME2(3)   NOT NULL CONSTRAINT [DF_fee_Concessions_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fee_FeeConcessions] PRIMARY KEY CLUSTERED ([ConcessionId] ASC),
    CONSTRAINT [FK_fee_Concessions_Demand] FOREIGN KEY ([DemandId]) REFERENCES [fee].[StudentFeeDemands] ([DemandId]),
    CONSTRAINT [CK_fee_Concessions_Status] CHECK ([Status] IN (N'Pending', N'Approved', N'Rejected'))
);
GO
