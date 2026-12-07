-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Ensures idempotent processing of Razorpay payment gateway webhook events (FR-FEE-04).

CREATE TABLE [fee].[ProcessedWebhooks]
(
    [WebhookEventId] NVARCHAR(100) NOT NULL,
    [GatewayName]    NVARCHAR(32)  NOT NULL,
    [PaymentId]      BIGINT        NULL,
    [PayloadHashHex] NVARCHAR(64)  NOT NULL,
    [ProcessedAtUtc] DATETIME2(3)  NOT NULL CONSTRAINT [DF_fee_Webhooks_ProcessedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fee_ProcessedWebhooks] PRIMARY KEY CLUSTERED ([WebhookEventId] ASC)
);
GO
