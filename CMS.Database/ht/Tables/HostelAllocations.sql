-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores student hostel room allocations with soft SIS reference and vacate history (FR-HST-01).

CREATE TABLE [ht].[HostelAllocations]
(
    [AllocationId]      BIGINT        IDENTITY(1, 1) NOT NULL,
    [RoomId]            BIGINT        NOT NULL,
    [HostelId]          BIGINT        NOT NULL,
    [AcademicYearId]    BIGINT        NOT NULL,
    [StudentId]         BIGINT        NOT NULL,
    [EnrolmentNo]       NVARCHAR(32)  NOT NULL,
    [StudentName]       NVARCHAR(150) NOT NULL,
    [BedLabel]          NVARCHAR(24)  NOT NULL CONSTRAINT [DF_ht_Allocations_Bed] DEFAULT (N'Bed-1'),
    [AllocatedFromDate] DATE          NOT NULL,
    [VacatedDate]       DATE          NULL,
    [AllocationStatus]  NVARCHAR(24)  NOT NULL CONSTRAINT [DF_ht_Allocations_Status] DEFAULT (N'Active'),
    [IsMessOpted]       BIT           NOT NULL CONSTRAINT [DF_ht_Allocations_Mess] DEFAULT (1),
    [UpdatedAtUtc]      DATETIME2(3)  NOT NULL CONSTRAINT [DF_ht_Allocations_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ht_HostelAllocations] PRIMARY KEY CLUSTERED ([AllocationId] ASC),
    CONSTRAINT [FK_ht_Allocations_Room] FOREIGN KEY ([RoomId]) REFERENCES [ht].[HostelRooms] ([RoomId]),
    CONSTRAINT [FK_ht_Allocations_Hostel] FOREIGN KEY ([HostelId]) REFERENCES [ht].[Hostels] ([HostelId]),
    CONSTRAINT [FK_ht_Allocations_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [CK_ht_HostelAllocations_Status] CHECK ([AllocationStatus] IN (N'Active', N'Vacated'))
);
GO

CREATE NONCLUSTERED INDEX [IX_ht_HostelAllocations_Student]
    ON [ht].[HostelAllocations] ([StudentId], [AllocationStatus]);
GO
