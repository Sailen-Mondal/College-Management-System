-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores campus buses/vans, seat capacity, occupancy, and driver details (FR-TRN-01).

CREATE TABLE [ht].[TransportVehicles]
(
    [VehicleId]      BIGINT       IDENTITY(1, 1) NOT NULL,
    [RegistrationNo] NVARCHAR(32) NOT NULL,
    [RouteId]        BIGINT       NOT NULL,
    [VehicleType]    NVARCHAR(24) NOT NULL CONSTRAINT [DF_ht_Vehicles_Type] DEFAULT (N'Bus'),
    [SeatCapacity]   INT          NOT NULL,
    [OccupiedSeats]  INT          NOT NULL CONSTRAINT [DF_ht_Vehicles_Occupied] DEFAULT (0),
    [DriverName]     NVARCHAR(120) NOT NULL,
    [DriverPhone]    NVARCHAR(20) NOT NULL,
    [IsActive]       BIT          NOT NULL CONSTRAINT [DF_ht_Vehicles_IsActive] DEFAULT (1),
    [UpdatedAtUtc]   DATETIME2(3) NOT NULL CONSTRAINT [DF_ht_Vehicles_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ht_TransportVehicles] PRIMARY KEY CLUSTERED ([VehicleId] ASC),
    CONSTRAINT [UQ_ht_TransportVehicles_Reg] UNIQUE ([RegistrationNo]),
    CONSTRAINT [FK_ht_TransportVehicles_Route] FOREIGN KEY ([RouteId]) REFERENCES [ht].[TransportRoutes] ([RouteId]),
    CONSTRAINT [CK_ht_TransportVehicles_Capacity] CHECK ([SeatCapacity] > 0 AND [OccupiedSeats] >= 0 AND [OccupiedSeats] <= [SeatCapacity])
);
GO
