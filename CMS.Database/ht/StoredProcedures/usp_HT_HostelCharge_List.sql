-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists monthly hostel and mess fee charges with Sprint 3/4 Fees demand sync status (FR-HST-02).

CREATE PROCEDURE [ht].[usp_HT_HostelCharge_List]
    @AcademicYearId BIGINT      = NULL,
    @StudentId      BIGINT      = NULL,
    @BillingMonth   NVARCHAR(7) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.[ChargeId],
        c.[AllocationId],
        a.[EnrolmentNo],
        a.[StudentName],
        h.[HostelCode],
        r.[RoomNumber],
        c.[StudentId],
        c.[AcademicYearId],
        c.[BillingMonth],
        c.[HostelFeeInr],
        c.[MessFeeInr],
        c.[TotalAmountInr],
        c.[FeeDemandId],
        c.[FeeSyncStatus],
        c.[CreatedAtUtc]
    FROM [ht].[HostelFeeCharges] AS c
    INNER JOIN [ht].[HostelAllocations] AS a ON a.[AllocationId] = c.[AllocationId]
    INNER JOIN [ht].[Hostels] AS h ON h.[HostelId] = a.[HostelId]
    INNER JOIN [ht].[HostelRooms] AS r ON r.[RoomId] = a.[RoomId]
    WHERE (@AcademicYearId IS NULL OR c.[AcademicYearId] = @AcademicYearId)
      AND (@StudentId IS NULL OR c.[StudentId] = @StudentId)
      AND (@BillingMonth IS NULL OR c.[BillingMonth] = @BillingMonth)
    ORDER BY c.[BillingMonth] DESC, a.[EnrolmentNo] ASC;
END;
GO
