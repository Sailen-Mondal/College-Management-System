-- Author: Anushka
-- Date: 2026-12-08
-- Purpose: Marks a hostel fee charge row as Synced with the linked FeeDemandId after Fees integration (FR-HST-02).

CREATE PROCEDURE [ht].[usp_HT_HostelCharge_MarkSynced]
    @ChargeId    BIGINT,
    @FeeDemandId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [ht].[HostelFeeCharges]
    SET
        [FeeDemandId]   = @FeeDemandId,
        [FeeSyncStatus] = N'Synced'
    WHERE [ChargeId] = @ChargeId
      AND [FeeSyncStatus] = N'Pending';

    SELECT @@ROWCOUNT AS [RowsAffected];
END;
GO
