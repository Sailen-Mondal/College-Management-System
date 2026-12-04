-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists pickup/drop stops along transport routes with stop-level term tariffs (FR-TRN-01, FR-TRN-02).

CREATE PROCEDURE [ht].[usp_HT_TransportStop_List]
    @RouteId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        s.[StopId],
        s.[RouteId],
        r.[RouteCode],
        r.[RouteName],
        s.[StopName],
        s.[StopOrder],
        s.[PickupTimeLabel],
        s.[TermFeeInr]
    FROM [ht].[TransportStops] AS s
    INNER JOIN [ht].[TransportRoutes] AS r ON r.[RouteId] = s.[RouteId]
    WHERE (@RouteId IS NULL OR s.[RouteId] = @RouteId)
    ORDER BY r.[RouteCode] ASC, s.[StopOrder] ASC, s.[StopName] ASC;
END;
GO
