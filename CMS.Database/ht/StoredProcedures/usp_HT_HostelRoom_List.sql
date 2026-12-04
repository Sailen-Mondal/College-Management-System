-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists hostel rooms and available bed capacity (FR-HST-01).

CREATE PROCEDURE [ht].[usp_HT_HostelRoom_List]
    @HostelId      BIGINT = NULL,
    @AvailableOnly BIT    = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.[RoomId],
        r.[HostelId],
        h.[HostelCode],
        h.[HostelName],
        r.[BlockName],
        r.[RoomNumber],
        r.[FloorNumber],
        r.[RoomType],
        r.[BedCapacity],
        r.[OccupiedBeds],
        (r.[BedCapacity] - r.[OccupiedBeds]) AS [AvailableBeds],
        r.[IsActive]
    FROM [ht].[HostelRooms] AS r
    INNER JOIN [ht].[Hostels] AS h ON h.[HostelId] = r.[HostelId]
    WHERE (@HostelId IS NULL OR r.[HostelId] = @HostelId)
      AND r.[IsActive] = 1
      AND (@AvailableOnly = 0 OR r.[OccupiedBeds] < r.[BedCapacity])
    ORDER BY h.[HostelCode] ASC, r.[BlockName] ASC, r.[RoomNumber] ASC;
END;
GO
