-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores fee refund requests and approval audit state (FR-FEE-07).

CREATE TABLE [fee].[FeeRefunds]
(
    [RefundId]         BIGINT         IDENTITY(1, 1) NOT NULL,
    [PaymentId]        BIGINT         NOT NULL,
    [StudentId]        BIGINT         NOT NULL,
    [AmountInr]        DECIMAL(12, 2) NOT NULL,
    [Reason]           NVARCHAR(300)  NOT NULL,
    [Status]           NVARCHAR(24)   NOT NULL CONSTRAINT [DF_fee_Refunds_Status] DEFAULT (N'Pending'),
    [ReviewedByUserId] BIGINT         NULL,
    [ReviewedAtUtc]    DATETIME2(3)   NULL,
    [CreatedAtUtc]     DATETIME2(3)   NOT NULL CONSTRAINT [DF_fee_Refunds_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fee_FeeRefunds] PRIMARY KEY CLUSTERED ([RefundId] ASC),
    CONSTRAINT [FK_fee_Refunds_Payment] FOREIGN KEY ([PaymentId]) REFERENCES [fee].[FeePayments] ([PaymentId]),
    CONSTRAINT [CK_fee_Refunds_Status] CHECK ([Status] IN (N'Pending', N'Approved', N'Processed', N'Rejected'))
);
GO
