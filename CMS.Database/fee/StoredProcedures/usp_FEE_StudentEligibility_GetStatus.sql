-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Sprint 3 IFeeDuesGateway contract checking overdue unpaid balances or uncleared/bounced cheques for Hall Tickets (v0.4 contract).

CREATE PROCEDURE [fee].[usp_FEE_StudentEligibility_GetStatus]
    @StudentId      BIGINT,
    @AcademicYearId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Outstanding DECIMAL(12, 2) = ISNULL((
        SELECT SUM([AmountInr] - [ConcessionAmountInr] - [PaidAmountInr])
        FROM [fee].[StudentFeeDemands]
        WHERE [StudentId] = @StudentId
          AND (@AcademicYearId IS NULL OR [AcademicYearId] = @AcademicYearId)
          AND [DemandStatus] IN (N'Pending', N'Partial')
          AND ([AmountInr] - [ConcessionAmountInr] - [PaidAmountInr]) > 0
    ), 0.00);

    DECLARE @HasUncleared BIT = CASE
        WHEN EXISTS (
            SELECT 1
            FROM [fee].[FeePayments]
            WHERE [StudentId] = @StudentId
              AND [ClearanceStatus] IN (N'PendingClearance', N'Bounced')
        ) THEN CAST(1 AS BIT)
        ELSE CAST(0 AS BIT)
    END;

    DECLARE @IsCleared BIT = CASE WHEN @Outstanding <= 0.00 AND @HasUncleared = 0 THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END;
    DECLARE @Reason NVARCHAR(200) = CASE
        WHEN @HasUncleared = 1 THEN N'Blocked: pending or bounced cheque clearance.'
        WHEN @Outstanding > 0.00 THEN N'Blocked: outstanding fee balance INR ' + CAST(@Outstanding AS NVARCHAR(24))
        ELSE N'Clear'
    END;

    SELECT
        @StudentId AS [StudentId],
        @IsCleared AS [IsCleared],
        @Outstanding AS [OutstandingAmountInr],
        @HasUncleared AS [HasUnclearedCheque],
        @Reason AS [Reason];
END;
GO
