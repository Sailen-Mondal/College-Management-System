-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Tracks 65%-74.99% attendance condonation applications and HOD/Principal approvals (FR-ATT-05, v0.4 contract).

CREATE TABLE [att].[CondonationRequests]
(
    [CondonationRequestId] BIGINT        IDENTITY(1, 1) NOT NULL,
    [AcademicYearId]       BIGINT        NOT NULL,
    [SemesterNumber]       INT           NOT NULL,
    [StudentId]            BIGINT        NOT NULL,
    [EnrolmentNo]          NVARCHAR(32)  NOT NULL,
    [StudentName]          NVARCHAR(150) NOT NULL,
    [CourseId]             BIGINT        NULL,
    [CurrentPercent]       DECIMAL(5, 2) NOT NULL,
    [Reason]               NVARCHAR(400) NOT NULL,
    [Status]               NVARCHAR(24)  NOT NULL CONSTRAINT [DF_att_Condonation_Status] DEFAULT (N'Pending'),
    [ReviewedByUserId]     BIGINT        NULL,
    [ReviewerRemarks]      NVARCHAR(300) NULL,
    [CreatedAtUtc]         DATETIME2(3)  NOT NULL CONSTRAINT [DF_att_Condonation_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [ReviewedAtUtc]        DATETIME2(3)  NULL,
    CONSTRAINT [PK_att_CondonationRequests] PRIMARY KEY CLUSTERED ([CondonationRequestId] ASC),
    CONSTRAINT [FK_att_Condonation_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_att_Condonation_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId]),
    CONSTRAINT [CK_att_Condonation_Status] CHECK ([Status] IN (N'Pending', N'Approved', N'Rejected'))
);
GO
