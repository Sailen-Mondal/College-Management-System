-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists campus hostels with aggregated room capacity and occupancy totals (FR-HST-01).

CREATE PROCEDURE [ht].[usp_HT_Hostel_List]
    @ActiveOnly BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH [RoomAgg] AS
    (
        SELECT
            [HostelId],
            COUNT(*) AS [RoomCount],
            ISNULL(SUM([BedCapacity]), 0) AS [TotalBeds],
            ISNULL(SUM([OccupiedBeds]), 0) AS [OccupiedBeds]
        FROM [ht].[HostelRooms]
        WHERE [IsActive] = 1
        GROUP BY [HostelId]
    )
    SELECT
        h.[HostelId],
        h.[HostelCode],
        h.[HostelName],
        h.[HostelType],
        h.[WardenName],
        h.[ContactPhone],
        h.[MonthlyHostelFeeInr],
        h.[MonthlyMessFeeInr],
        h.[IsActive],
        ISNULL(ra.[RoomCount], 0) AS [RoomCount],
        ISNULL(ra.[TotalBeds], 0) AS [TotalBeds],
        ISNULL(ra.[OccupiedBeds], 0) AS [OccupiedBeds]
    FROM [ht].[Hostels] AS h
    LEFT JOIN [RoomAgg] AS ra ON ra.[HostelId] = h.[HostelId]
    WHERE (@ActiveOnly IS NULL OR @ActiveOnly = 0 OR h.[IsActive] = 1)
    ORDER BY h.[HostelCode] ASC;
END;
GO
