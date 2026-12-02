-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores faculty leave applications, HOD/Principal approval decisions, and substitute assignments (FR-FAC-03, FR-FAC-05).

CREATE TABLE [fac].[FacultyLeaveRequests]
(
    [LeaveRequestId]      BIGINT        IDENTITY(1, 1) NOT NULL,
    [FacultyId]           BIGINT        NOT NULL,
    [AcademicYearId]      BIGINT        NOT NULL,
    [LeaveTypeId]         BIGINT        NOT NULL,
    [FromDate]            DATE          NOT NULL,
    [ToDate]              DATE          NOT NULL,
    [TotalDays]           DECIMAL(5, 1) NOT NULL,
    [IsHalfDay]           BIT           NOT NULL CONSTRAINT [DF_fac_FacultyLeaveRequests_HalfDay] DEFAULT (0),
    [Reason]              NVARCHAR(500) NOT NULL,
    [SubstituteFacultyId] BIGINT        NULL,
    [Status]              NVARCHAR(24)  NOT NULL CONSTRAINT [DF_fac_FacultyLeaveRequests_Status] DEFAULT (N'Pending'),
    [AppliedAtUtc]        DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_FacultyLeaveRequests_AppliedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [ReviewedByUserId]    BIGINT        NULL,
    [ReviewedByRole]      NVARCHAR(32)  NULL,
    [ReviewerRemarks]     NVARCHAR(500) NULL,
    [ReviewedAtUtc]       DATETIME2(3)  NULL,
    [UpdatedAtUtc]        DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_FacultyLeaveRequests_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fac_FacultyLeaveRequests] PRIMARY KEY CLUSTERED ([LeaveRequestId] ASC),
    CONSTRAINT [FK_fac_FacultyLeaveRequests_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_fac_FacultyLeaveRequests_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_fac_FacultyLeaveRequests_LeaveType] FOREIGN KEY ([LeaveTypeId]) REFERENCES [fac].[LeaveTypes] ([LeaveTypeId]),
    CONSTRAINT [FK_fac_FacultyLeaveRequests_Substitute] FOREIGN KEY ([SubstituteFacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [CK_fac_FacultyLeaveRequests_Dates] CHECK ([ToDate] >= [FromDate]),
    CONSTRAINT [CK_fac_FacultyLeaveRequests_Days] CHECK ([TotalDays] > 0 AND [TotalDays] <= 366),
    CONSTRAINT [CK_fac_FacultyLeaveRequests_Status] CHECK ([Status] IN (N'Pending', N'HodApproved', N'Approved', N'Rejected', N'Cancelled'))
);
GO

CREATE NONCLUSTERED INDEX [IX_fac_FacultyLeaveRequests_FacultyStatus]
    ON [fac].[FacultyLeaveRequests] ([FacultyId] ASC, [Status] ASC, [FromDate] DESC)
    INCLUDE ([ToDate], [TotalDays], [LeaveTypeId]);
GO

CREATE NONCLUSTERED INDEX [IX_fac_FacultyLeaveRequests_YearDates]
    ON [fac].[FacultyLeaveRequests] ([AcademicYearId] ASC, [FromDate] ASC, [ToDate] ASC)
    INCLUDE ([FacultyId], [Status], [TotalDays], [LeaveTypeId]);
GO
