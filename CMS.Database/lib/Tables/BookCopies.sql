-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores barcoded physical book copies per catalogue title (FR-LIB-01).

CREATE TABLE [lib].[BookCopies]
(
    [CopyId]          BIGINT       IDENTITY(1, 1) NOT NULL,
    [BookId]          BIGINT       NOT NULL,
    [Barcode]         NVARCHAR(48) NOT NULL,
    [AccessionNo]     NVARCHAR(48) NOT NULL,
    [ConditionStatus] NVARCHAR(32) NOT NULL CONSTRAINT [DF_lib_BookCopies_Condition] DEFAULT (N'Good'),
    [CopyStatus]      NVARCHAR(32) NOT NULL CONSTRAINT [DF_lib_BookCopies_Status] DEFAULT (N'Available'),
    [AcquiredDate]    DATE         NULL,
    [CreatedAtUtc]    DATETIME2(3) NOT NULL CONSTRAINT [DF_lib_BookCopies_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]    DATETIME2(3) NOT NULL CONSTRAINT [DF_lib_BookCopies_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_lib_BookCopies] PRIMARY KEY CLUSTERED ([CopyId] ASC),
    CONSTRAINT [UQ_lib_BookCopies_Barcode] UNIQUE ([Barcode]),
    CONSTRAINT [UQ_lib_BookCopies_AccessionNo] UNIQUE ([AccessionNo]),
    CONSTRAINT [FK_lib_BookCopies_Book] FOREIGN KEY ([BookId]) REFERENCES [lib].[Books] ([BookId]),
    CONSTRAINT [CK_lib_BookCopies_Condition] CHECK ([ConditionStatus] IN (N'New', N'Good', N'Fair', N'Damaged')),
    CONSTRAINT [CK_lib_BookCopies_Status] CHECK ([CopyStatus] IN (N'Available', N'Issued', N'Reserved', N'Lost', N'Damaged', N'Retired'))
);
GO

CREATE NONCLUSTERED INDEX [IX_lib_BookCopies_Book_Status]
    ON [lib].[BookCopies] ([BookId], [CopyStatus]);
GO
