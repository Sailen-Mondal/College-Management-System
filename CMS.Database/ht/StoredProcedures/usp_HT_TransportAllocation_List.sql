-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists student bus transport pass assignments and linked stop tariffs (FR-TRN-01, FR-TRN-02).

CREATE PROCEDURE [ht].[usp_HT_TransportAllocation_List]
    @RouteId          BIGINT       = NULL,
    @AcademicYearId   BIGINT       = NULL,
    @StudentId        BIGINT       = NULL,
    @AllocationStatus NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ta.[TransportAllocationId],
        ta.[RouteId],
        r.[RouteCode],
        r.[RouteName],
        ta.[StopId],
        s.[StopName],
        s.[PickupTimeLabel],
        ta.[VehicleId],
        v.[RegistrationNo] AS [VehicleRegistrationNo],
        v.[DriverName],
        ta.[AcademicYearId],
        ay.[YearCode],
        ta.[StudentId],
        ta.[EnrolmentNo],
        ta.[StudentName],
        ta.[PassNumber],
        ta.[TermFeeInr],
        ta.[FeeDemandId],
        ta.[FeeSyncStatus],
        ta.[AllocatedFromDate],
        ta.[VacatedDate],
        ta.[AllocationStatus]
    FROM [ht].[TransportAllocations] AS ta
    INNER JOIN [ht].[TransportRoutes] AS r ON r.[RouteId] = ta.[RouteId]
    INNER JOIN [ht].[TransportStops] AS s ON s.[StopId] = ta.[StopId]
    INNER JOIN [ht].[TransportVehicles] AS v ON v.[VehicleId] = ta.[VehicleId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = ta.[AcademicYearId]
    WHERE (@RouteId IS NULL OR ta.[RouteId] = @RouteId)
      AND (@AcademicYearId IS NULL OR ta.[AcademicYearId] = @AcademicYearId)
      AND (@StudentId IS NULL OR ta.[StudentId] = @StudentId)
      AND (@AllocationStatus IS NULL OR ta.[AllocationStatus] = @AllocationStatus)
    ORDER BY
        CASE WHEN ta.[AllocationStatus] = N'Active' THEN 0 ELSE 1 END ASC,
        r.[RouteCode] ASC,
        ta.[EnrolmentNo] ASC;
END;
GO
