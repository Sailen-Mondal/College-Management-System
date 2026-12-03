-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores role-based Library borrowing limits, loan durations, renewal caps, and INR daily fines (FR-LIB-02, FR-LIB-03).

CREATE TABLE [lib].[BorrowingPolicies]
(
    [PolicyId]        BIGINT        IDENTITY(1, 1) NOT NULL,
    [MemberType]      NVARCHAR(32)  NOT NULL,
    [MaxBooksAllowed] INT           NOT NULL,
    [LoanDays]        INT           NOT NULL,
    [MaxRenewals]     INT           NOT NULL CONSTRAINT [DF_lib_Policies_MaxRenewals] DEFAULT (1),
    [FinePerDayInr]   DECIMAL(8, 2) NOT NULL CONSTRAINT [DF_lib_Policies_FinePerDay] DEFAULT (5.00),
    [GraceDays]       INT           NOT NULL CONSTRAINT [DF_lib_Policies_GraceDays] DEFAULT (0),
    [IsActive]        BIT           NOT NULL CONSTRAINT [DF_lib_Policies_IsActive] DEFAULT (1),
    [UpdatedAtUtc]    DATETIME2(3)  NOT NULL CONSTRAINT [DF_lib_Policies_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_lib_BorrowingPolicies] PRIMARY KEY CLUSTERED ([PolicyId] ASC),
    CONSTRAINT [UQ_lib_BorrowingPolicies_MemberType] UNIQUE ([MemberType]),
    CONSTRAINT [CK_lib_BorrowingPolicies_MemberType] CHECK ([MemberType] IN (N'Student', N'Faculty', N'Staff'))
);
GO
