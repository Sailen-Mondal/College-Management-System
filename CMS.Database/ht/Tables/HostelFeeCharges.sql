-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores monthly hostel room and mess charges linked to Sprint 3/4 Fees demand sync (FR-HST-02).

CREATE TABLE [ht].[HostelFeeCharges]
(
    [ChargeId]       BIGINT         IDENTITY(1, 1) NOT NULL,
    [AllocationId]   BIGINT         NOT NULL,
    [StudentId]      BIGINT         NOT NULL,
    [AcademicYearId] BIGINT         NOT NULL,
    [BillingMonth]   NVARCHAR(7)    NOT NULL,
    [HostelFeeInr]   DECIMAL(10, 2) NOT NULL,
    [MessFeeInr]     DECIMAL(10, 2) NOT NULL,
    [TotalAmountInr] DECIMAL(10, 2) NOT NULL,
    [FeeDemandId]    BIGINT         NULL,
    [FeeSyncStatus]  NVARCHAR(24)   NOT NULL CONSTRAINT [DF_ht_HostelCharges_FeeSync] DEFAULT (N'Pending'),
    [CreatedAtUtc]   DATETIME2(3)   NOT NULL CONSTRAINT [DF_ht_HostelCharges_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ht_HostelFeeCharges] PRIMARY KEY CLUSTERED ([ChargeId] ASC),
    CONSTRAINT [UQ_ht_HostelCharges_AllocMonth] UNIQUE ([AllocationId], [BillingMonth]),
    CONSTRAINT [FK_ht_HostelCharges_Alloc] FOREIGN KEY ([AllocationId]) REFERENCES [ht].[HostelAllocations] ([AllocationId]),
    CONSTRAINT [CK_ht_HostelCharges_FeeSync] CHECK ([FeeSyncStatus] IN (N'Pending', N'Synced', N'Waived'))
);
GO
