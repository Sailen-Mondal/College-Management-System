-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Master table of faculty leave categories, quotas, and paid/unpaid payroll flags (FR-FAC-03, FR-FAC-05).

CREATE TABLE [fac].[LeaveTypes]
(
    [LeaveTypeId]        BIGINT        IDENTITY(1, 1) NOT NULL,
    [LeaveCode]          NVARCHAR(16)  NOT NULL,
    [LeaveName]          NVARCHAR(80)  NOT NULL,
    [DefaultAnnualQuota] DECIMAL(5, 1) NOT NULL CONSTRAINT [DF_fac_LeaveTypes_Quota] DEFAULT (12.0),
    [IsPaid]             BIT           NOT NULL CONSTRAINT [DF_fac_LeaveTypes_IsPaid] DEFAULT (1),
    [AllowCarryForward]  BIT           NOT NULL CONSTRAINT [DF_fac_LeaveTypes_Carry] DEFAULT (0),
    [MaxConsecutiveDays] INT           NOT NULL CONSTRAINT [DF_fac_LeaveTypes_MaxConsec] DEFAULT (30),
    [RequiresDocument]   BIT           NOT NULL CONSTRAINT [DF_fac_LeaveTypes_Doc] DEFAULT (0),
    [IsActive]           BIT           NOT NULL CONSTRAINT [DF_fac_LeaveTypes_IsActive] DEFAULT (1),
    [CreatedAtUtc]       DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_LeaveTypes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fac_LeaveTypes] PRIMARY KEY CLUSTERED ([LeaveTypeId] ASC),
    CONSTRAINT [UQ_fac_LeaveTypes_Code] UNIQUE NONCLUSTERED ([LeaveCode] ASC),
    CONSTRAINT [CK_fac_LeaveTypes_Quota] CHECK ([DefaultAnnualQuota] >= 0 AND [DefaultAnnualQuota] <= 366),
    CONSTRAINT [CK_fac_LeaveTypes_MaxConsec] CHECK ([MaxConsecutiveDays] >= 1 AND [MaxConsecutiveDays] <= 366)
);
GO
