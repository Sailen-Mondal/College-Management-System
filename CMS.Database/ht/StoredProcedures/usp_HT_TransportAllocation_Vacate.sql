-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Vacates a student bus pass allocation and frees the vehicle seat (FR-TRN-01).

CREATE PROCEDURE [ht].[usp_HT_TransportAllocation_Vacate]
    @TransportAllocationId BIGINT,
    @VacatedDate           DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveDate DATE = ISNULL(@VacatedDate, CAST(SYSUTCDATETIME() AS DATE));
    DECLARE @VehicleId BIGINT;
    DECLARE @Status NVARCHAR(24);

    BEGIN TRAN;

    SELECT TOP (1)
        @VehicleId = [VehicleId],
        @Status    = [AllocationStatus]
    FROM [ht].[TransportAllocations] WITH (UPDLOCK, HOLDLOCK)
    WHERE [TransportAllocationId] = @TransportAllocationId;

    IF @VehicleId IS NULL OR @Status <> N'Active'
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    UPDATE [ht].[TransportAllocations]
    SET
        [AllocationStatus] = N'Vacated',
        [VacatedDate]      = @EffectiveDate,
        [UpdatedAtUtc]     = SYSUTCDATETIME()
    WHERE [TransportAllocationId] = @TransportAllocationId;

    UPDATE [ht].[TransportVehicles]
    SET
        [OccupiedSeats] = CASE WHEN [OccupiedSeats] > 0 THEN [OccupiedSeats] - 1 ELSE 0 END,
        [UpdatedAtUtc]  = SYSUTCDATETIME()
    WHERE [VehicleId] = @VehicleId;

    COMMIT TRAN;

    SELECT 1 AS [RowsAffected];
END;
GO
