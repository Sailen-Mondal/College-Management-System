-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists, creates, and reviews student fee refund requests (FR-FEE-07).

CREATE PROCEDURE [fee].[usp_FEE_Refund_List]
    @StudentId BIGINT       = NULL,
    @Status    NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.[RefundId],
        r.[PaymentId],
        p.[ReceiptNo],
        r.[StudentId],
        s.[EnrolmentNo],
        s.[FullName] AS [StudentName],
        r.[AmountInr],
        r.[Reason],
        r.[Status],
        r.[ReviewedByUserId],
        r.[ReviewedAtUtc],
        r.[CreatedAtUtc]
    FROM [fee].[FeeRefunds] AS r
    INNER JOIN [fee].[FeePayments] AS p ON p.[PaymentId] = r.[PaymentId]
    INNER JOIN [sis].[Students] AS s ON s.[StudentId] = r.[StudentId]
    WHERE (@StudentId IS NULL OR r.[StudentId] = @StudentId)
      AND (@Status IS NULL OR r.[Status] = @Status)
    ORDER BY r.[CreatedAtUtc] DESC;
END;
GO
