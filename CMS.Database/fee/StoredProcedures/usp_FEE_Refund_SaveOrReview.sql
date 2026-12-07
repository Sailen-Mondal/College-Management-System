-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates or reviews a student fee refund request (FR-FEE-07).

CREATE PROCEDURE [fee].[usp_FEE_Refund_SaveOrReview]
    @RefundId         BIGINT         = NULL,
    @PaymentId        BIGINT         = NULL,
    @AmountInr        DECIMAL(12, 2) = 0.00,
    @Reason           NVARCHAR(300)  = NULL,
    @Status           NVARCHAR(24)   = N'Pending',
    @ReviewedByUserId BIGINT         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF ISNULL(@RefundId, 0) = 0
    BEGIN
        DECLARE @StudentId BIGINT = (SELECT [StudentId] FROM [fee].[FeePayments] WHERE [PaymentId] = @PaymentId);
        IF @StudentId IS NULL
        BEGIN
            SELECT CAST(0 AS BIGINT) AS [RefundId];
            RETURN;
        END

        INSERT INTO [fee].[FeeRefunds] ([PaymentId], [StudentId], [AmountInr], [Reason], [Status])
        VALUES (@PaymentId, @StudentId, @AmountInr, ISNULL(@Reason, N'Fee refund request'), N'Pending');

        SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [RefundId];
        RETURN;
    END

    UPDATE [fee].[FeeRefunds]
    SET [Status] = @Status, [ReviewedByUserId] = @ReviewedByUserId, [ReviewedAtUtc] = SYSUTCDATETIME()
    WHERE [RefundId] = @RefundId;

    SELECT @RefundId AS [RefundId];
END;
GO
