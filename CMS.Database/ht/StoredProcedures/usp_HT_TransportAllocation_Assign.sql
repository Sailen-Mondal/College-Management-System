-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Atomically assigns a student to a transport route, stop, and vehicle verifying seat capacity (FR-TRN-01, FR-TRN-02).

CREATE PROCEDURE [ht].[usp_HT_TransportAllocation_Assign]
    @RouteId           BIGINT,
    @StopId            BIGINT,
    @VehicleId         BIGINT,
    @AcademicYearId    BIGINT,
    @StudentId         BIGINT,
    @EnrolmentNo       NVARCHAR(32),
    @StudentName       NVARCHAR(150),
    @AllocatedFromDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @FromDate DATE = ISNULL(@AllocatedFromDate, CAST(SYSUTCDATETIME() AS DATE));
    DECLARE @TermFee DECIMAL(10, 2);
    DECLARE @VehicleRouteId BIGINT;
    DECLARE @SeatCapacity INT;
    DECLARE @OccupiedSeats INT;
    DECLARE @VehicleActive BIT;

    BEGIN TRAN;

    SELECT TOP (1)
        @VehicleRouteId = [RouteId],
        @SeatCapacity   = [SeatCapacity],
        @OccupiedSeats  = [OccupiedSeats],
        @VehicleActive  = [IsActive]
    FROM [ht].[TransportVehicles] WITH (UPDLOCK, HOLDLOCK)
    WHERE [VehicleId] = @VehicleId;

    IF @VehicleRouteId IS NULL OR @VehicleActive = 0 OR @VehicleRouteId <> @RouteId
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Selected vehicle is inactive or does not serve this route.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [TransportAllocationId], CAST(0.00 AS DECIMAL(10, 2)) AS [TermFeeInr];
        RETURN;
    END

    IF @OccupiedSeats >= @SeatCapacity
    BEGIN
        ROLLBACK TRAN;
        SELECT -2 AS [ResultCode], N'Selected transport vehicle has no remaining seats.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [TransportAllocationId], CAST(0.00 AS DECIMAL(10, 2)) AS [TermFeeInr];
        RETURN;
    END

    SELECT TOP (1) @TermFee = [TermFeeInr]
    FROM [ht].[TransportStops]
    WHERE [StopId] = @StopId AND [RouteId] = @RouteId;

    IF @TermFee IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Selected boarding stop does not belong to this route.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [TransportAllocationId], CAST(0.00 AS DECIMAL(10, 2)) AS [TermFeeInr];
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM [ht].[TransportAllocations] WITH (UPDLOCK, HOLDLOCK)
        WHERE [StudentId] = @StudentId
          AND [AcademicYearId] = @AcademicYearId
          AND [AllocationStatus] = N'Active'
    )
    BEGIN
        ROLLBACK TRAN;
        SELECT -3 AS [ResultCode], N'Student already holds an active bus pass in this academic year.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [TransportAllocationId], CAST(0.00 AS DECIMAL(10, 2)) AS [TermFeeInr];
        RETURN;
    END

    DECLARE @PassNo NVARCHAR(32) = N'TRN-' + REPLACE(CAST(@AcademicYearId AS NVARCHAR(8)), N' ', N'') + N'-' + RIGHT(N'000000' + CAST(@StudentId AS NVARCHAR(12)), 6) + N'-' + RIGHT(CAST(ABS(CHECKSUM(NEWID())) AS NVARCHAR(10)), 4);

    INSERT INTO [ht].[TransportAllocations]
    ([RouteId], [StopId], [VehicleId], [AcademicYearId], [StudentId], [EnrolmentNo], [StudentName], [PassNumber], [TermFeeInr], [FeeSyncStatus], [AllocatedFromDate], [AllocationStatus])
    VALUES
    (@RouteId, @StopId, @VehicleId, @AcademicYearId, @StudentId, @EnrolmentNo, @StudentName, @PassNo, @TermFee, N'Pending', @FromDate, N'Active');

    DECLARE @AllocId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    UPDATE [ht].[TransportVehicles]
    SET [OccupiedSeats] = [OccupiedSeats] + 1, [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [VehicleId] = @VehicleId;

    COMMIT TRAN;

    SELECT 0 AS [ResultCode], N'Transport pass assigned.' AS [ResultMessage], @AllocId AS [TransportAllocationId], @TermFee AS [TermFeeInr];
END;
GO
