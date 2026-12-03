-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores classrooms, laboratories, seminar halls, and capacity metadata for timetable scheduling (FR-TT-01).

CREATE TABLE [tt].[Rooms]
(
    [RoomId]       BIGINT        IDENTITY(1, 1) NOT NULL,
    [DepartmentId] BIGINT        NULL,
    [RoomCode]     NVARCHAR(32)  NOT NULL,
    [RoomName]     NVARCHAR(120) NOT NULL,
    [BuildingName] NVARCHAR(80)  NOT NULL CONSTRAINT [DF_tt_Rooms_BuildingName] DEFAULT (N'Main Academic Block'),
    [FloorLabel]   NVARCHAR(32)  NULL,
    [RoomType]     NVARCHAR(24)  NOT NULL CONSTRAINT [DF_tt_Rooms_RoomType] DEFAULT (N'Classroom'),
    [Capacity]     INT           NOT NULL,
    [HasProjector] BIT           NOT NULL CONSTRAINT [DF_tt_Rooms_HasProjector] DEFAULT (1),
    [HasComputers] BIT           NOT NULL CONSTRAINT [DF_tt_Rooms_HasComputers] DEFAULT (0),
    [IsActive]     BIT           NOT NULL CONSTRAINT [DF_tt_Rooms_IsActive] DEFAULT (1),
    [CreatedAtUtc] DATETIME2(3)  NOT NULL CONSTRAINT [DF_tt_Rooms_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc] DATETIME2(3)  NOT NULL CONSTRAINT [DF_tt_Rooms_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_tt_Rooms] PRIMARY KEY CLUSTERED ([RoomId] ASC),
    CONSTRAINT [FK_tt_Rooms_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [UQ_tt_Rooms_RoomCode] UNIQUE NONCLUSTERED ([RoomCode] ASC),
    CONSTRAINT [CK_tt_Rooms_RoomType] CHECK ([RoomType] IN (N'Classroom', N'Lab', N'SeminarHall', N'DrawingHall', N'Auditorium')),
    CONSTRAINT [CK_tt_Rooms_Capacity] CHECK ([Capacity] >= 1 AND [Capacity] <= 1000)
);
GO

CREATE NONCLUSTERED INDEX [IX_tt_Rooms_TypeActive]
    ON [tt].[Rooms] ([IsActive] ASC, [RoomType] ASC, [DepartmentId] ASC)
    INCLUDE ([RoomCode], [RoomName], [BuildingName], [Capacity], [HasProjector], [HasComputers]);
GO
