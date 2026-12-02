-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Configures institutional fee heads consumed by Fees, Admissions, Library, and Hostel modules (FR-MST-04).

CREATE TABLE [mst].[FeeHeads]
(
    [FeeHeadId]    BIGINT        IDENTITY(1, 1) NOT NULL,
    [FeeHeadCode]  NVARCHAR(32)  NOT NULL,
    [FeeHeadName]  NVARCHAR(128) NOT NULL,
    [Category]     NVARCHAR(32)  NOT NULL,
    [IsRefundable] BIT           NOT NULL CONSTRAINT [DF_mst_FeeHeads_IsRefundable] DEFAULT (0),
    [IsActive]     BIT           NOT NULL CONSTRAINT [DF_mst_FeeHeads_IsActive] DEFAULT (1),
    [CreatedAtUtc] DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_FeeHeads_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_FeeHeads] PRIMARY KEY CLUSTERED ([FeeHeadId] ASC),
    CONSTRAINT [UQ_mst_FeeHeads_Code] UNIQUE NONCLUSTERED ([FeeHeadCode] ASC),
    CONSTRAINT [CK_mst_FeeHeads_Category] CHECK ([Category] IN (N'Tuition', N'Exam', N'Hostel', N'Transport', N'Library', N'Misc'))
);
GO
