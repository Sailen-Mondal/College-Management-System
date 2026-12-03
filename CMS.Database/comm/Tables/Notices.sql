-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores institutional notices and circulars with category, priority, lifecycle status, and expiry window (FR-COM-01).

CREATE TABLE [comm].[Notices]
(
    [NoticeId]          BIGINT         IDENTITY(1, 1) NOT NULL,
    [NoticeNumber]      NVARCHAR(40)   NOT NULL,
    [Title]             NVARCHAR(200)  NOT NULL,
    [Category]          NVARCHAR(40)   NOT NULL,
    [Priority]          NVARCHAR(20)   NOT NULL CONSTRAINT [DF_comm_Notices_Priority] DEFAULT (N'Normal'),
    [Summary]           NVARCHAR(400)  NULL,
    [Body]              NVARCHAR(MAX)  NOT NULL,
    [IsPinned]          BIT            NOT NULL CONSTRAINT [DF_comm_Notices_IsPinned] DEFAULT (0),
    [Status]            NVARCHAR(24)   NOT NULL CONSTRAINT [DF_comm_Notices_Status] DEFAULT (N'Draft'),
    [AcademicYearId]    BIGINT         NULL,
    [PublishedAtUtc]    DATETIME2(3)   NULL,
    [ExpiresAtUtc]      DATETIME2(3)   NULL,
    [CreatedByUserId]   BIGINT         NULL,
    [CreatedByName]     NVARCHAR(150)  NULL,
    [PublishedByUserId] BIGINT         NULL,
    [CreatedAtUtc]      DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_Notices_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]      DATETIME2(3)   NOT NULL CONSTRAINT [DF_comm_Notices_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_comm_Notices] PRIMARY KEY CLUSTERED ([NoticeId] ASC),
    CONSTRAINT [UQ_comm_Notices_NoticeNumber] UNIQUE NONCLUSTERED ([NoticeNumber] ASC),
    CONSTRAINT [FK_comm_Notices_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [CK_comm_Notices_Category] CHECK ([Category] IN (N'Academic', N'Examination', N'Fee', N'Event', N'Holiday', N'General', N'Urgent')),
    CONSTRAINT [CK_comm_Notices_Priority] CHECK ([Priority] IN (N'Normal', N'Important', N'Urgent')),
    CONSTRAINT [CK_comm_Notices_Status] CHECK ([Status] IN (N'Draft', N'Published', N'Archived')),
    CONSTRAINT [CK_comm_Notices_Expiry] CHECK ([ExpiresAtUtc] IS NULL OR [PublishedAtUtc] IS NULL OR [ExpiresAtUtc] >= [PublishedAtUtc])
);
GO

CREATE NONCLUSTERED INDEX [IX_comm_Notices_StatusPublished]
    ON [comm].[Notices] ([Status] ASC, [IsPinned] DESC, [PublishedAtUtc] DESC, [NoticeId] DESC)
    INCLUDE ([NoticeNumber], [Title], [Category], [Priority], [ExpiresAtUtc]);
GO
