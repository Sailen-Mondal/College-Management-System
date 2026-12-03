-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists transport routes with stop count and total vehicle seat occupancy (FR-TRN-01).

CREATE PROCEDURE [ht].[usp_HT_TransportRoute_List]
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH [StopAgg] AS
    (
        SELECT [RouteId], COUNT(*) AS [StopCount]
        FROM [ht].[TransportStops]
        GROUP BY [RouteId]
    ),
    [VehAgg] AS
    (
        SELECT [RouteId], ISNULL(SUM([SeatCapacity]), 0) AS [TotalSeats], ISNULL(SUM([OccupiedSeats]), 0) AS [OccupiedSeats]
        FROM [ht].[TransportVehicles]
        WHERE [IsActive] = 1
        GROUP BY [RouteId]
    )
    SELECT
        r.[RouteId],
        r.[RouteCode],
        r.[RouteName],
        r.[StartPoint],
        r.[EndPoint],
        r.[DefaultTermFeeInr],
        r.[IsActive],
        ISNULL(sa.[StopCount], 0) AS [StopCount],
        ISNULL(va.[TotalSeats], 0) AS [TotalSeats],
        ISNULL(va.[OccupiedSeats], 0) AS [OccupiedSeats]
    FROM [ht].[TransportRoutes] AS r
    LEFT JOIN [StopAgg] AS sa ON sa.[RouteId] = r.[RouteId]
    LEFT JOIN [VehAgg] AS va ON va.[RouteId] = r.[RouteId]
    WHERE (@ActiveOnly IS NULL OR @ActiveOnly = 0 OR r.[IsActive] = 1)
    ORDER BY r.[RouteCode] ASC;
END;
GO
