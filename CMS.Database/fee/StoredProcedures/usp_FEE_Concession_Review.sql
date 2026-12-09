-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Approves or rejects a fee concession and credits the underlying demand balance atomically (FR-FEE-03).

CREATE PROCEDURE [fee].[usp_FEE_Concession_Review]
    @ConcessionId     BIGINT,
    @Status           NVARCHAR(24),
    @ReviewedByUserId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DemandId BIGINT;
    DECLARE @Amount DECIMAL(12, 2);
    DECLARE @CurrentStatus NVARCHAR(24);

    BEGIN TRAN;

    SELECT TOP (1)
        @DemandId      = [DemandId],
        @Amount        = [AmountInr],
        @CurrentStatus = [Status]
    FROM [fee].[FeeConcessions] WITH (UPDLOCK, HOLDLOCK)
    WHERE [ConcessionId] = @ConcessionId;

    IF @DemandId IS NULL OR @CurrentStatus <> N'Pending'
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    UPDATE [fee].[FeeConcessions]
    SET [Status] = @Status, [ReviewedByUserId] = @ReviewedByUserId, [ReviewedAtUtc] = SYSUTCDATETIME()
    WHERE [ConcessionId] = @ConcessionId;

    IF @Status = N'Approved'
    BEGIN
        UPDATE [fee].[StudentFeeDemands]
        SET
            [ConcessionAmountInr] = CASE
                WHEN ([ConcessionAmountInr] + @Amount) > ([AmountInr] - [PaidAmountInr]) THEN ([AmountInr] - [PaidAmountInr])
                ELSE [ConcessionAmountInr] + @Amount
            END,
            [DemandStatus] = CASE
                WHEN ([PaidAmountInr] + CASE WHEN ([ConcessionAmountInr] + @Amount) > ([AmountInr] - [PaidAmountInr]) THEN ([AmountInr] - [PaidAmountInr]) ELSE [ConcessionAmountInr] + @Amount END) >= [AmountInr]
                    THEN (CASE WHEN [PaidAmountInr] > 0 THEN N'Paid' ELSE N'Waived' END)
                ELSE [DemandStatus]
            END,
            [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [DemandId] = @DemandId;
    END

    COMMIT TRAN;

    SELECT 1 AS [RowsAffected];
END;
GO
