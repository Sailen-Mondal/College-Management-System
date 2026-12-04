-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists transport vehicles, drivers, and live seat availability (FR-TRN-01).

CREATE PROCEDURE [ht].[usp_HT_TransportVehicle_List]
    @RouteId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        v.[VehicleId],
        v.[RegistrationNo],
        v.[RouteId],
        r.[RouteCode],
        r.[RouteName],
        v.[VehicleType],
        v.[SeatCapacity],
        v.[OccupiedSeats],
        (v.[SeatCapacity] - v.[OccupiedSeats]) AS [AvailableSeats],
        v.[DriverName],
        v.[DriverPhone],
        v.[IsActive]
    FROM [ht].[TransportVehicles] AS v
    INNER JOIN [ht].[TransportRoutes] AS r ON r.[RouteId] = v.[RouteId]
    WHERE (@RouteId IS NULL OR v.[RouteId] = @RouteId)
      AND v.[IsActive] = 1
    ORDER BY r.[RouteCode] ASC, v.[RegistrationNo] ASC;
END;
GO
