-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Generates monthly hostel and mess charges idempotently for active residents (FR-HST-02).

CREATE PROCEDURE [ht].[usp_HT_HostelCharge_Generate]
    @AcademicYearId BIGINT,
    @BillingMonth   NVARCHAR(7),
    @HostelId       BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [ht].[HostelFeeCharges]
    (
        [AllocationId], [StudentId], [AcademicYearId], [BillingMonth],
        [HostelFeeInr], [MessFeeInr], [TotalAmountInr], [FeeSyncStatus]
    )
    SELECT
        a.[AllocationId],
        a.[StudentId],
        a.[AcademicYearId],
        @BillingMonth,
        h.[MonthlyHostelFeeInr],
        CASE WHEN a.[IsMessOpted] = 1 THEN h.[MonthlyMessFeeInr] ELSE 0.00 END,
        h.[MonthlyHostelFeeInr] + CASE WHEN a.[IsMessOpted] = 1 THEN h.[MonthlyMessFeeInr] ELSE 0.00 END,
        N'Pending'
    FROM [ht].[HostelAllocations] AS a
    INNER JOIN [ht].[Hostels] AS h ON h.[HostelId] = a.[HostelId]
    WHERE a.[AcademicYearId] = @AcademicYearId
      AND a.[AllocationStatus] = N'Active'
      AND (@HostelId IS NULL OR a.[HostelId] = @HostelId)
      AND NOT EXISTS
      (
          SELECT 1
          FROM [ht].[HostelFeeCharges] AS existing
          WHERE existing.[AllocationId] = a.[AllocationId]
            AND existing.[BillingMonth] = @BillingMonth
      );

    SELECT @@ROWCOUNT AS [GeneratedCount];
END;
GO
