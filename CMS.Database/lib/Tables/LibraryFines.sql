-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores overdue and lost-book INR fine assessments with Sprint 3/4 Fee module sync tracking (FR-LIB-03).

CREATE TABLE [lib].[LibraryFines]
(
    [FineId]         BIGINT         IDENTITY(1, 1) NOT NULL,
    [LoanId]         BIGINT         NOT NULL,
    [MemberId]       BIGINT         NOT NULL,
    [FineType]       NVARCHAR(24)   NOT NULL,
    [FineAmountInr]  DECIMAL(10, 2) NOT NULL,
    [FineStatus]     NVARCHAR(24)   NOT NULL CONSTRAINT [DF_lib_Fines_Status] DEFAULT (N'Pending'),
    [FeeDemandId]    BIGINT         NULL,
    [FeeSyncStatus]  NVARCHAR(32)   NOT NULL CONSTRAINT [DF_lib_Fines_FeeSyncStatus] DEFAULT (N'Pending'),
    [WaivedByUserId] BIGINT         NULL,
    [WaiveReason]    NVARCHAR(250)  NULL,
    [PaidAtUtc]      DATETIME2(3)   NULL,
    [CreatedAtUtc]   DATETIME2(3)   NOT NULL CONSTRAINT [DF_lib_Fines_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]   DATETIME2(3)   NOT NULL CONSTRAINT [DF_lib_Fines_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_lib_LibraryFines] PRIMARY KEY CLUSTERED ([FineId] ASC),
    CONSTRAINT [FK_lib_Fines_Loan] FOREIGN KEY ([LoanId]) REFERENCES [lib].[BookLoans] ([LoanId]),
    CONSTRAINT [FK_lib_Fines_Member] FOREIGN KEY ([MemberId]) REFERENCES [lib].[LibraryMembers] ([MemberId]),
    CONSTRAINT [CK_lib_LibraryFines_Type] CHECK ([FineType] IN (N'Overdue', N'LostBook', N'Damaged')),
    CONSTRAINT [CK_lib_LibraryFines_Status] CHECK ([FineStatus] IN (N'Pending', N'Paid', N'Waived')),
    CONSTRAINT [CK_lib_LibraryFines_FeeSyncStatus] CHECK ([FeeSyncStatus] IN (N'Pending', N'Synced', N'Waived', N'SettledLocally'))
);
GO

CREATE NONCLUSTERED INDEX [IX_lib_LibraryFines_Member_Status]
    ON [lib].[LibraryFines] ([MemberId], [FineStatus]);
GO
