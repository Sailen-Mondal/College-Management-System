-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Indian campus Hostels, Rooms, Bus Routes, Stops, Vehicles, and Student allocations (FR-HST-01..02, FR-TRN-01..02).

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');

-- 1. Hostels
MERGE INTO [ht].[Hostels] AS target
USING (VALUES
    (N'HST-VBH', N'Vivekananda Boys Hostel', N'Boys',  N'Prof. Debashis Sen', N'+919830031001', CAST(4500.00 AS DECIMAL(10, 2)), CAST(3200.00 AS DECIMAL(10, 2))),
    (N'HST-SNH', N'Sarojini Girls Hostel',   N'Girls', N'Dr. Nandini Basu',   N'+919830031002', CAST(4500.00 AS DECIMAL(10, 2)), CAST(3200.00 AS DECIMAL(10, 2)))
) AS src ([HostelCode], [HostelName], [HostelType], [WardenName], [ContactPhone], [MonthlyHostelFeeInr], [MonthlyMessFeeInr])
ON target.[HostelCode] = src.[HostelCode]
WHEN NOT MATCHED THEN
    INSERT ([HostelCode], [HostelName], [HostelType], [WardenName], [ContactPhone], [MonthlyHostelFeeInr], [MonthlyMessFeeInr], [IsActive])
    VALUES (src.[HostelCode], src.[HostelName], src.[HostelType], src.[WardenName], src.[ContactPhone], src.[MonthlyHostelFeeInr], src.[MonthlyMessFeeInr], 1);

DECLARE @BoysHostelId BIGINT = (SELECT [HostelId] FROM [ht].[Hostels] WHERE [HostelCode] = N'HST-VBH');
DECLARE @GirlsHostelId BIGINT = (SELECT [HostelId] FROM [ht].[Hostels] WHERE [HostelCode] = N'HST-SNH');

IF @BoysHostelId IS NOT NULL AND @GirlsHostelId IS NOT NULL
BEGIN
    MERGE INTO [ht].[HostelRooms] AS target
    USING (VALUES
        (@BoysHostelId,  N'Block A', N'101', 1, N'Double', 2),
        (@BoysHostelId,  N'Block A', N'102', 1, N'Triple', 3),
        (@GirlsHostelId, N'Block B', N'201', 2, N'Double', 2)
    ) AS src ([HostelId], [BlockName], [RoomNumber], [FloorNumber], [RoomType], [BedCapacity])
    ON target.[HostelId] = src.[HostelId] AND target.[BlockName] = src.[BlockName] AND target.[RoomNumber] = src.[RoomNumber]
    WHEN NOT MATCHED THEN
        INSERT ([HostelId], [BlockName], [RoomNumber], [FloorNumber], [RoomType], [BedCapacity], [OccupiedBeds], [IsActive])
        VALUES (src.[HostelId], src.[BlockName], src.[RoomNumber], src.[FloorNumber], src.[RoomType], src.[BedCapacity], 0, 1);

    DECLARE @BoysRoom101 BIGINT = (SELECT [RoomId] FROM [ht].[HostelRooms] WHERE [HostelId] = @BoysHostelId AND [BlockName] = N'Block A' AND [RoomNumber] = N'101');
    DECLARE @GirlsRoom201 BIGINT = (SELECT [RoomId] FROM [ht].[HostelRooms] WHERE [HostelId] = @GirlsHostelId AND [BlockName] = N'Block B' AND [RoomNumber] = N'201');

    IF @ActiveYearId IS NOT NULL AND @BoysRoom101 IS NOT NULL AND @GirlsRoom201 IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM [ht].[HostelAllocations] WHERE [StudentId] = 1001 AND [AcademicYearId] = @ActiveYearId AND [AllocationStatus] = N'Active')
        BEGIN
            INSERT INTO [ht].[HostelAllocations] ([RoomId], [HostelId], [AcademicYearId], [StudentId], [EnrolmentNo], [StudentName], [BedLabel], [AllocatedFromDate], [AllocationStatus], [IsMessOpted])
            VALUES (@BoysRoom101, @BoysHostelId, @ActiveYearId, 1001, N'VITM26CSE001', N'Rahul Sharma', N'Bed-1', '2026-08-01', N'Active', 1);
            UPDATE [ht].[HostelRooms] SET [OccupiedBeds] = [OccupiedBeds] + 1 WHERE [RoomId] = @BoysRoom101 AND [OccupiedBeds] < [BedCapacity];
        END

        IF NOT EXISTS (SELECT 1 FROM [ht].[HostelAllocations] WHERE [StudentId] = 1002 AND [AcademicYearId] = @ActiveYearId AND [AllocationStatus] = N'Active')
        BEGIN
            INSERT INTO [ht].[HostelAllocations] ([RoomId], [HostelId], [AcademicYearId], [StudentId], [EnrolmentNo], [StudentName], [BedLabel], [AllocatedFromDate], [AllocationStatus], [IsMessOpted])
            VALUES (@GirlsRoom201, @GirlsHostelId, @ActiveYearId, 1002, N'VITM26CSE002', N'Priya Banerjee', N'Bed-1', '2026-08-01', N'Active', 1);
            UPDATE [ht].[HostelRooms] SET [OccupiedBeds] = [OccupiedBeds] + 1 WHERE [RoomId] = @GirlsRoom201 AND [OccupiedBeds] < [BedCapacity];
        END
    END
END

-- 2. Transport Routes, Stops & Vehicles
MERGE INTO [ht].[TransportRoutes] AS target
USING (VALUES
    (N'RT-SL-01', N'Salt Lake - New Town Corridor', N'Ultadanga HUDCO', N'Campus Main Gate', CAST(12000.00 AS DECIMAL(10, 2))),
    (N'RT-GR-02', N'Garia - Ruby EM Bypass Corridor', N'Garia More',     N'Campus Main Gate', CAST(14500.00 AS DECIMAL(10, 2)))
) AS src ([RouteCode], [RouteName], [StartPoint], [EndPoint], [DefaultTermFeeInr])
ON target.[RouteCode] = src.[RouteCode]
WHEN NOT MATCHED THEN
    INSERT ([RouteCode], [RouteName], [StartPoint], [EndPoint], [DefaultTermFeeInr], [IsActive])
    VALUES (src.[RouteCode], src.[RouteName], src.[StartPoint], src.[EndPoint], src.[DefaultTermFeeInr], 1);

DECLARE @Route1Id BIGINT = (SELECT [RouteId] FROM [ht].[TransportRoutes] WHERE [RouteCode] = N'RT-SL-01');
DECLARE @Route2Id BIGINT = (SELECT [RouteId] FROM [ht].[TransportRoutes] WHERE [RouteCode] = N'RT-GR-02');

IF @Route1Id IS NOT NULL AND @Route2Id IS NOT NULL
BEGIN
    MERGE INTO [ht].[TransportStops] AS target
    USING (VALUES
        (@Route1Id, N'Karunamoyee Bus Terminus', 1, N'07:45 AM', CAST(11000.00 AS DECIMAL(10, 2))),
        (@Route1Id, N'Sector V Webel More',      2, N'08:05 AM', CAST(10000.00 AS DECIMAL(10, 2))),
        (@Route2Id, N'Ruby Hospital Crossing',   1, N'07:50 AM', CAST(13500.00 AS DECIMAL(10, 2)))
    ) AS src ([RouteId], [StopName], [StopOrder], [PickupTimeLabel], [TermFeeInr])
    ON target.[RouteId] = src.[RouteId] AND target.[StopName] = src.[StopName]
    WHEN NOT MATCHED THEN
        INSERT ([RouteId], [StopName], [StopOrder], [PickupTimeLabel], [TermFeeInr])
        VALUES (src.[RouteId], src.[StopName], src.[StopOrder], src.[PickupTimeLabel], src.[TermFeeInr]);

    MERGE INTO [ht].[TransportVehicles] AS target
    USING (VALUES
        (N'WB-07-AB-4101', @Route1Id, N'Bus', 42, N'Subrata Das',  N'+919830041001'),
        (N'WB-07-CD-4102', @Route2Id, N'Bus', 42, N'Bikash Mondal', N'+919830041002')
    ) AS src ([RegistrationNo], [RouteId], [VehicleType], [SeatCapacity], [DriverName], [DriverPhone])
    ON target.[RegistrationNo] = src.[RegistrationNo]
    WHEN NOT MATCHED THEN
        INSERT ([RegistrationNo], [RouteId], [VehicleType], [SeatCapacity], [OccupiedSeats], [DriverName], [DriverPhone], [IsActive])
        VALUES (src.[RegistrationNo], src.[RouteId], src.[VehicleType], src.[SeatCapacity], 0, src.[DriverName], src.[DriverPhone], 1);

    DECLARE @StopSecV BIGINT = (SELECT [StopId] FROM [ht].[TransportStops] WHERE [RouteId] = @Route1Id AND [StopName] = N'Sector V Webel More');
    DECLARE @Bus1Id BIGINT = (SELECT [VehicleId] FROM [ht].[TransportVehicles] WHERE [RegistrationNo] = N'WB-07-AB-4101');

    IF @ActiveYearId IS NOT NULL AND @StopSecV IS NOT NULL AND @Bus1Id IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [ht].[TransportAllocations] WHERE [StudentId] = 1003 AND [AcademicYearId] = @ActiveYearId AND [AllocationStatus] = N'Active')
    BEGIN
        INSERT INTO [ht].[TransportAllocations] ([RouteId], [StopId], [VehicleId], [AcademicYearId], [StudentId], [EnrolmentNo], [StudentName], [PassNumber], [TermFeeInr], [FeeSyncStatus], [AllocatedFromDate], [AllocationStatus])
        VALUES (@Route1Id, @StopSecV, @Bus1Id, @ActiveYearId, 1003, N'VITM26CSE003', N'Amitava Roy', N'TRN-2026-001003', 10000.00, N'Pending', '2026-08-01', N'Active');
        UPDATE [ht].[TransportVehicles] SET [OccupiedSeats] = [OccupiedSeats] + 1 WHERE [VehicleId] = @Bus1Id AND [OccupiedSeats] < [SeatCapacity];
    END
END

PRINT N'[11_HostelTransport_Seed] Idempotent Indian Hostel & Transport baseline applied.';
GO
