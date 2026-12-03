-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Processes a verified online payment gateway webhook idempotently preventing replay double-credit (FR-FEE-04).

CREATE PROCEDURE [fee].[usp_FEE_Webhook_ProcessPayment]
    @WebhookEventId   NVARCHAR(100),
    @GatewayName      NVARCHAR(32),
    @PayloadHashHex   NVARCHAR(64),
    @DemandId         BIGINT,
    @AmountInr        DECIMAL(12, 2),
    @GatewayOrderId   NVARCHAR(64),
    @GatewayPaymentId NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF EXISTS (SELECT 1 FROM [fee].[ProcessedWebhooks] WITH (UPDLOCK, HOLDLOCK) WHERE [WebhookEventId] = @WebhookEventId)
    BEGIN
        COMMIT TRAN;
        SELECT 1 AS [IsDuplicate], CAST(NULL AS BIGINT) AS [PaymentId], CAST(NULL AS NVARCHAR(40)) AS [ReceiptNo];
        RETURN;
    END

    DECLARE @StudentId BIGINT = (SELECT [StudentId] FROM [fee].[StudentFeeDemands] WHERE [DemandId] = @DemandId);
    IF @StudentId IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [IsDuplicate], CAST(NULL AS BIGINT) AS [PaymentId], CAST(NULL AS NVARCHAR(40)) AS [ReceiptNo];
        RETURN;
    END

    DECLARE @SeqVal BIGINT = NEXT VALUE FOR [fee].[SeqReceiptNumber];
    DECLARE @ReceiptNo NVARCHAR(40) = N'REC-FY26-' + RIGHT(N'000000' + CAST(@SeqVal AS NVARCHAR(12)), 6);

    INSERT INTO [fee].[FeePayments]
    ([ReceiptNo], [DemandId], [StudentId], [AmountInr], [PaymentMode], [GatewayOrderId], [GatewayPaymentId], [ClearanceStatus], [Remarks])
    VALUES
    (@ReceiptNo, @DemandId, @StudentId, @AmountInr, N'Online', @GatewayOrderId, @GatewayPaymentId, N'Cleared', N'Webhook reconciled');

    DECLARE @PaymentId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    INSERT INTO [fee].[ProcessedWebhooks] ([WebhookEventId], [GatewayName], [PaymentId], [PayloadHashHex])
    VALUES (@WebhookEventId, @GatewayName, @PaymentId, @PayloadHashHex);

    UPDATE [fee].[StudentFeeDemands]
    SET
        [PaidAmountInr] = CASE WHEN ([PaidAmountInr] + @AmountInr) > ([AmountInr] - [ConcessionAmountInr]) THEN ([AmountInr] - [ConcessionAmountInr]) ELSE [PaidAmountInr] + @AmountInr END,
        [DemandStatus]  = CASE WHEN ([PaidAmountInr] + @AmountInr + [ConcessionAmountInr]) >= [AmountInr] THEN N'Paid' ELSE N'Partial' END,
        [UpdatedAtUtc]  = SYSUTCDATETIME()
    WHERE [DemandId] = @DemandId;

    COMMIT TRAN;

    SELECT 0 AS [IsDuplicate], @PaymentId AS [PaymentId], @ReceiptNo AS [ReceiptNo];
END;
GO
