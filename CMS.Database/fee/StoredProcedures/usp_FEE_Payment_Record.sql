-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Records counter or online payment with SEQUENCE receipt numbering and demand settlement (FR-FEE-04, FR-FEE-05).

CREATE PROCEDURE [fee].[usp_FEE_Payment_Record]
    @DemandId          BIGINT,
    @AmountInr         DECIMAL(12, 2),
    @PaymentMode       NVARCHAR(24),
    @GatewayOrderId    NVARCHAR(64)  = NULL,
    @GatewayPaymentId  NVARCHAR(64)  = NULL,
    @InstrumentNo      NVARCHAR(64)  = NULL,
    @BankName          NVARCHAR(100) = NULL,
    @CollectedByUserId BIGINT        = NULL,
    @Remarks           NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @StudentId BIGINT;
    DECLARE @Remaining DECIMAL(12, 2);

    BEGIN TRAN;

    SELECT TOP (1)
        @StudentId = [StudentId],
        @Remaining = ([AmountInr] - [ConcessionAmountInr] - [PaidAmountInr])
    FROM [fee].[StudentFeeDemands] WITH (UPDLOCK, HOLDLOCK)
    WHERE [DemandId] = @DemandId;

    IF @StudentId IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Fee demand not found.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [PaymentId], CAST(NULL AS NVARCHAR(40)) AS [ReceiptNo];
        RETURN;
    END

    IF @AmountInr <= 0 OR @AmountInr > @Remaining
    BEGIN
        ROLLBACK TRAN;
        SELECT -2 AS [ResultCode], N'Payment amount must be positive and cannot exceed remaining demand balance.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [PaymentId], CAST(NULL AS NVARCHAR(40)) AS [ReceiptNo];
        RETURN;
    END

    DECLARE @SeqVal BIGINT = NEXT VALUE FOR [fee].[SeqReceiptNumber];
    DECLARE @ReceiptNo NVARCHAR(40) = N'REC-FY26-' + RIGHT(N'000000' + CAST(@SeqVal AS NVARCHAR(12)), 6);
    DECLARE @Clearance NVARCHAR(24) = CASE WHEN @PaymentMode = N'Cheque' THEN N'PendingClearance' ELSE N'Cleared' END;

    INSERT INTO [fee].[FeePayments]
    (
        [ReceiptNo], [DemandId], [StudentId], [AmountInr], [PaymentMode],
        [GatewayOrderId], [GatewayPaymentId], [InstrumentNo], [BankName],
        [ClearanceStatus], [CollectedByUserId], [Remarks]
    )
    VALUES
    (
        @ReceiptNo, @DemandId, @StudentId, @AmountInr, @PaymentMode,
        @GatewayOrderId, @GatewayPaymentId, @InstrumentNo, @BankName,
        @Clearance, @CollectedByUserId, @Remarks
    );

    DECLARE @PaymentId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    IF @Clearance = N'Cleared'
    BEGIN
        UPDATE [fee].[StudentFeeDemands]
        SET
            [PaidAmountInr] = [PaidAmountInr] + @AmountInr,
            [DemandStatus]  = CASE
                WHEN ([PaidAmountInr] + @AmountInr + [ConcessionAmountInr]) >= [AmountInr] THEN N'Paid'
                ELSE N'Partial'
            END,
            [UpdatedAtUtc]  = SYSUTCDATETIME()
        WHERE [DemandId] = @DemandId;
    END

    COMMIT TRAN;

    SELECT 0 AS [ResultCode], N'Payment recorded.' AS [ResultMessage], @PaymentId AS [PaymentId], @ReceiptNo AS [ReceiptNo];
END;
GO
