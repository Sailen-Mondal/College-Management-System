-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists fee payment receipts with student and demand metadata for Tally export and receipt PDFs (FR-FEE-05, FR-FEE-08).

CREATE PROCEDURE [fee].[usp_FEE_Payment_List]
    @StudentId       BIGINT       = NULL,
    @ClearanceStatus NVARCHAR(24) = NULL,
    @FromDate        DATE         = NULL,
    @ToDate          DATE         = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.[PaymentId],
        p.[ReceiptNo],
        p.[DemandId],
        d.[DemandNo],
        d.[FeeHeadCode],
        d.[FeeCategory],
        p.[StudentId],
        d.[EnrolmentNo],
        d.[StudentName],
        p.[AmountInr],
        p.[PaymentMode],
        p.[GatewayOrderId],
        p.[GatewayPaymentId],
        p.[InstrumentNo],
        p.[BankName],
        p.[ClearanceStatus],
        p.[BouncePenaltyInr],
        p.[PaidAtUtc],
        p.[Remarks]
    FROM [fee].[FeePayments] AS p
    INNER JOIN [fee].[StudentFeeDemands] AS d ON d.[DemandId] = p.[DemandId]
    WHERE (@StudentId IS NULL OR p.[StudentId] = @StudentId)
      AND (@ClearanceStatus IS NULL OR p.[ClearanceStatus] = @ClearanceStatus)
      AND (@FromDate IS NULL OR CAST(p.[PaidAtUtc] AS DATE) >= @FromDate)
      AND (@ToDate IS NULL OR CAST(p.[PaidAtUtc] AS DATE) <= @ToDate)
    ORDER BY p.[PaidAtUtc] DESC, p.[PaymentId] DESC;
END;
GO
