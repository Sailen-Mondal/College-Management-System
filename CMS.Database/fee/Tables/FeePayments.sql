-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores counter and gateway payments, auto-numbered receipts, and cheque clearance states (FR-FEE-04, FR-FEE-05).

CREATE TABLE [fee].[FeePayments]
(
    [PaymentId]        BIGINT         IDENTITY(1, 1) NOT NULL,
    [ReceiptNo]        NVARCHAR(40)   NOT NULL,
    [DemandId]         BIGINT         NOT NULL,
    [StudentId]        BIGINT         NOT NULL,
    [AmountInr]        DECIMAL(12, 2) NOT NULL,
    [PaymentMode]      NVARCHAR(24)   NOT NULL,
    [GatewayOrderId]   NVARCHAR(64)   NULL,
    [GatewayPaymentId] NVARCHAR(64)   NULL,
    [InstrumentNo]     NVARCHAR(64)   NULL,
    [BankName]         NVARCHAR(100)  NULL,
    [ClearanceStatus]  NVARCHAR(24)   NOT NULL CONSTRAINT [DF_fee_Payments_Clearance] DEFAULT (N'Cleared'),
    [BouncePenaltyInr] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_fee_Payments_Bounce] DEFAULT (0.00),
    [PaidAtUtc]        DATETIME2(3)   NOT NULL CONSTRAINT [DF_fee_Payments_PaidAt] DEFAULT (SYSUTCDATETIME()),
    [CollectedByUserId] BIGINT        NULL,
    [Remarks]          NVARCHAR(300)  NULL,
    CONSTRAINT [PK_fee_FeePayments] PRIMARY KEY CLUSTERED ([PaymentId] ASC),
    CONSTRAINT [UQ_fee_FeePayments_Receipt] UNIQUE ([ReceiptNo]),
    CONSTRAINT [FK_fee_Payments_Demand] FOREIGN KEY ([DemandId]) REFERENCES [fee].[StudentFeeDemands] ([DemandId]),
    CONSTRAINT [CK_fee_Payments_Mode] CHECK ([PaymentMode] IN (N'Online', N'Cash', N'Cheque', N'DD')),
    CONSTRAINT [CK_fee_Payments_Clearance] CHECK ([ClearanceStatus] IN (N'Cleared', N'PendingClearance', N'Bounced'))
);
GO

CREATE NONCLUSTERED INDEX [IX_fee_Payments_Student_Clearance]
    ON [fee].[FeePayments] ([StudentId], [ClearanceStatus]);
GO
