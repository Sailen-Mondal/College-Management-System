-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Tracks per-faculty, per-academic-year leave quotas, carry-forward, pending reservations, and used balances (FR-FAC-03).

CREATE TABLE [fac].[LeaveBalances]
(
    [LeaveBalanceId]     BIGINT        IDENTITY(1, 1) NOT NULL,
    [FacultyId]          BIGINT        NOT NULL,
    [AcademicYearId]     BIGINT        NOT NULL,
    [LeaveTypeId]        BIGINT        NOT NULL,
    [AllocatedDays]      DECIMAL(5, 1) NOT NULL,
    [CarriedForwardDays] DECIMAL(5, 1) NOT NULL CONSTRAINT [DF_fac_LeaveBalances_Carried] DEFAULT (0.0),
    [UsedDays]           DECIMAL(5, 1) NOT NULL CONSTRAINT [DF_fac_LeaveBalances_Used] DEFAULT (0.0),
    [PendingDays]        DECIMAL(5, 1) NOT NULL CONSTRAINT [DF_fac_LeaveBalances_Pending] DEFAULT (0.0),
    [UpdatedAtUtc]       DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_LeaveBalances_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fac_LeaveBalances] PRIMARY KEY CLUSTERED ([LeaveBalanceId] ASC),
    CONSTRAINT [FK_fac_LeaveBalances_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_fac_LeaveBalances_AcademicYear] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_fac_LeaveBalances_LeaveType] FOREIGN KEY ([LeaveTypeId]) REFERENCES [fac].[LeaveTypes] ([LeaveTypeId]),
    CONSTRAINT [UQ_fac_LeaveBalances_Key] UNIQUE NONCLUSTERED ([FacultyId] ASC, [AcademicYearId] ASC, [LeaveTypeId] ASC),
    CONSTRAINT [CK_fac_LeaveBalances_NonNegative] CHECK ([AllocatedDays] >= 0 AND [CarriedForwardDays] >= 0 AND [UsedDays] >= 0 AND [PendingDays] >= 0),
    CONSTRAINT [CK_fac_LeaveBalances_WithinQuota] CHECK (([UsedDays] + [PendingDays]) <= ([AllocatedDays] + [CarriedForwardDays]))
);
GO
