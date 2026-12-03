-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores academic, examination, cultural, technical, and institutional calendar events (FR-COM-03).

CREATE TABLE [comm].[AcademicEvents]
(
    [AcademicEventId]  BIGINT         IDENTITY(1, 1) NOT NULL,
    [AcademicYearId]   BIGINT         NULL,
    [DepartmentId]     BIGINT         NULL,
    [Title]            NVARCHAR(200)  NOT NULL,
    [EventType]        NVARCHAR(40)   NOT NULL,
    [Description]      NVARCHAR(2000) NULL,
    [Venue]            NVARCHAR(150)  NULL,
    [StartDateTimeUtc] DATETIME2(3)   NOT NULL,
    [EndDateTimeUtc]   DATETIME2(3)   NOT NULL,
    [IsAllDay]         BIT            NOT NULL CONSTRAINT [DF_comm_AcademicEvents_IsAllDay] DEFAULT (0),
    [AudienceRoleCode] NVARCHAR(64)   NULL,
    [Status]           NVARCHAR(24)   NOT NULL CONSTRAINT [DF_comm_AcademicEvents_Status] DEFAULT (N'Scheduled'),
    [CreatedByUserId]  BIGINT         NULL,
    [CreatedByName]    NVARCHAR(150)  NULL,
    [CreatedAtUtc]     DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_AcademicEvents_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]     DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_AcademicEvents_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_AcademicEvents] PRIMARY KEY CLUSTERED ([AcademicEventId] ASC),
    CONSTRAINT [FK_comm_AcademicEvents_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_comm_AcademicEvents_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [CK_comm_AcademicEvents_DateRange] CHECK ([EndDateTimeUtc] >= [StartDateTimeUtc]),
    CONSTRAINT [CK_comm_AcademicEvents_EventType] CHECK ([EventType] IN (N'Academic', N'Examination', N'Cultural', N'Technical', N'Sports', N'Workshop', N'Holiday', N'Convocation', N'Other')),
    CONSTRAINT [CK_comm_AcademicEvents_Status] CHECK ([Status] IN (N'Scheduled', N'Completed', N'Cancelled'))
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_AcademicEvents_DateWindow]
    ON [comm].[AcademicEvents] ([StartDateTimeUtc] ASC, [EndDateTimeUtc] ASC, [Status] ASC);
GO
