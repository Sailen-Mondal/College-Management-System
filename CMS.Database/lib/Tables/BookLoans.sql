-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores book circulation issue, renewal, and return transactions (FR-LIB-02).

CREATE TABLE [lib].[BookLoans]
(
    [LoanId]           BIGINT        IDENTITY(1, 1) NOT NULL,
    [CopyId]           BIGINT        NOT NULL,
    [BookId]           BIGINT        NOT NULL,
    [MemberId]         BIGINT        NOT NULL,
    [IssuedAtUtc]      DATETIME2(3)  NOT NULL CONSTRAINT [DF_lib_Loans_IssuedAt] DEFAULT (SYSUTCDATETIME()),
    [DueDateUtc]       DATETIME2(3)  NOT NULL,
    [ReturnedAtUtc]    DATETIME2(3)  NULL,
    [RenewalCount]     INT           NOT NULL CONSTRAINT [DF_lib_Loans_RenewalCount] DEFAULT (0),
    [LoanStatus]       NVARCHAR(24)  NOT NULL CONSTRAINT [DF_lib_Loans_Status] DEFAULT (N'Active'),
    [IssuedByUserId]   BIGINT        NULL,
    [ReturnedByUserId] BIGINT        NULL,
    [Remarks]          NVARCHAR(300) NULL,
    [UpdatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_lib_Loans_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_lib_BookLoans] PRIMARY KEY CLUSTERED ([LoanId] ASC),
    CONSTRAINT [FK_lib_Loans_Copy] FOREIGN KEY ([CopyId]) REFERENCES [lib].[BookCopies] ([CopyId]),
    CONSTRAINT [FK_lib_Loans_Book] FOREIGN KEY ([BookId]) REFERENCES [lib].[Books] ([BookId]),
    CONSTRAINT [FK_lib_Loans_Member] FOREIGN KEY ([MemberId]) REFERENCES [lib].[LibraryMembers] ([MemberId]),
    CONSTRAINT [CK_lib_BookLoans_Status] CHECK ([LoanStatus] IN (N'Active', N'Returned', N'Lost'))
);
GO

CREATE NONCLUSTERED INDEX [IX_lib_BookLoans_Member_Status]
    ON [lib].[BookLoans] ([MemberId], [LoanStatus])
    INCLUDE ([CopyId], [BookId], [DueDateUtc], [RenewalCount]);
GO
