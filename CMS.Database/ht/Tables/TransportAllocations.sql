-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores student route/stop bus pass allocations and stop-based transport fee linkage (FR-TRN-01, FR-TRN-02).

CREATE TABLE [ht].[TransportAllocations]
(
    [TransportAllocationId] BIGINT         IDENTITY(1, 1) NOT NULL,
    [RouteId]               BIGINT         NOT NULL,
    [StopId]                BIGINT         NOT NULL,
    [VehicleId]             BIGINT         NOT NULL,
    [AcademicYearId]        BIGINT         NOT NULL,
    [StudentId]             BIGINT         NOT NULL,
    [EnrolmentNo]           NVARCHAR(32)   NOT NULL,
    [StudentName]           NVARCHAR(150)  NOT NULL,
    [PassNumber]            NVARCHAR(32)   NOT NULL,
    [TermFeeInr]            DECIMAL(10, 2) NOT NULL,
    [FeeDemandId]           BIGINT         NULL,
    [FeeSyncStatus]         NVARCHAR(24)   NOT NULL CONSTRAINT [DF_ht_TransportAlloc_FeeSync] DEFAULT (N'Pending'),
    [AllocatedFromDate]     DATE           NOT NULL,
    [VacatedDate]           DATE           NULL,
    [AllocationStatus]      NVARCHAR(24)   NOT NULL CONSTRAINT [DF_ht_TransportAlloc_Status] DEFAULT (N'Active'),
    [UpdatedAtUtc]          DATETIME2(3)   NOT NULL CONSTRAINT [DF_ht_TransportAlloc_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ht_TransportAllocations] PRIMARY KEY CLUSTERED ([TransportAllocationId] ASC),
    CONSTRAINT [UQ_ht_TransportAllocations_Pass] UNIQUE ([PassNumber]),
    CONSTRAINT [FK_ht_TransportAlloc_Route] FOREIGN KEY ([RouteId]) REFERENCES [ht].[TransportRoutes] ([RouteId]),
    CONSTRAINT [FK_ht_TransportAlloc_Stop] FOREIGN KEY ([StopId]) REFERENCES [ht].[TransportStops] ([StopId]),
    CONSTRAINT [FK_ht_TransportAlloc_Vehicle] FOREIGN KEY ([VehicleId]) REFERENCES [ht].[TransportVehicles] ([VehicleId]),
    CONSTRAINT [FK_ht_TransportAlloc_Year] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [CK_ht_TransportAlloc_Status] CHECK ([AllocationStatus] IN (N'Active', N'Vacated')),
    CONSTRAINT [CK_ht_TransportAlloc_FeeSync] CHECK ([FeeSyncStatus] IN (N'Pending', N'Synced', N'Waived'))
);
GO

CREATE NONCLUSTERED INDEX [IX_ht_TransportAllocations_Student]
    ON [ht].[TransportAllocations] ([StudentId], [AllocationStatus]);
GO
