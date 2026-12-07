-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Updates Library fine payment, waiver, or Sprint 3/4 Fees module demand sync status (FR-LIB-03).

CREATE PROCEDURE [lib].[usp_LIB_Fine_UpdateStatus]
    @FineId         BIGINT,
    @FineStatus     NVARCHAR(24),
    @ActorUserId    BIGINT        = NULL,
    @WaiveReason    NVARCHAR(250) = NULL,
    @FeeDemandId    BIGINT        = NULL,
    @FeeSyncStatus  NVARCHAR(32)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE [lib].[LibraryFines]
    SET
        [FineStatus]     = @FineStatus,
        [WaivedByUserId] = CASE WHEN @FineStatus = N'Waived' THEN @ActorUserId ELSE [WaivedByUserId] END,
        [WaiveReason]    = CASE WHEN @FineStatus = N'Waived' THEN @WaiveReason ELSE [WaiveReason] END,
        [PaidAtUtc]      = CASE WHEN @FineStatus = N'Paid' THEN SYSUTCDATETIME() ELSE [PaidAtUtc] END,
        [FeeDemandId]    = ISNULL(@FeeDemandId, [FeeDemandId]),
        [FeeSyncStatus]  = ISNULL(@FeeSyncStatus, CASE WHEN @FineStatus = N'Waived' THEN N'Waived' WHEN @FineStatus = N'Paid' THEN N'SettledLocally' ELSE [FeeSyncStatus] END),
        [UpdatedAtUtc]   = SYSUTCDATETIME()
    WHERE [FineId] = @FineId;

    SELECT @@ROWCOUNT AS [RowsAffected];
END;
GO
