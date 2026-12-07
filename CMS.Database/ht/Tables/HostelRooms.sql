-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores hostel blocks, rooms, bed capacity, and live occupancy counts (FR-HST-01).

CREATE TABLE [ht].[HostelRooms]
(
    [RoomId]       BIGINT       IDENTITY(1, 1) NOT NULL,
    [HostelId]     BIGINT       NOT NULL,
    [BlockName]    NVARCHAR(40) NOT NULL CONSTRAINT [DF_ht_HostelRooms_Block] DEFAULT (N'Block A'),
    [RoomNumber]   NVARCHAR(24) NOT NULL,
    [FloorNumber]  INT          NOT NULL CONSTRAINT [DF_ht_HostelRooms_Floor] DEFAULT (1),
    [RoomType]     NVARCHAR(24) NOT NULL CONSTRAINT [DF_ht_HostelRooms_Type] DEFAULT (N'Double'),
    [BedCapacity]  INT          NOT NULL,
    [OccupiedBeds] INT          NOT NULL CONSTRAINT [DF_ht_HostelRooms_Occupied] DEFAULT (0),
    [IsActive]     BIT          NOT NULL CONSTRAINT [DF_ht_HostelRooms_IsActive] DEFAULT (1),
    [UpdatedAtUtc] DATETIME2(3) NOT NULL CONSTRAINT [DF_ht_HostelRooms_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ht_HostelRooms] PRIMARY KEY CLUSTERED ([RoomId] ASC),
    CONSTRAINT [UQ_ht_HostelRooms_Room] UNIQUE ([HostelId], [BlockName], [RoomNumber]),
    CONSTRAINT [FK_ht_HostelRooms_Hostel] FOREIGN KEY ([HostelId]) REFERENCES [ht].[Hostels] ([HostelId]),
    CONSTRAINT [CK_ht_HostelRooms_Type] CHECK ([RoomType] IN (N'Single', N'Double', N'Triple', N'Dorm')),
    CONSTRAINT [CK_ht_HostelRooms_Capacity] CHECK ([BedCapacity] > 0 AND [OccupiedBeds] >= 0 AND [OccupiedBeds] <= [BedCapacity])
);
GO
