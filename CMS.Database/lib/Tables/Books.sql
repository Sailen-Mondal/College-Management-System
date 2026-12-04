-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores Library bibliographic book catalogue metadata (FR-LIB-01, FR-LIB-04).

CREATE TABLE [lib].[Books]
(
    [BookId]          BIGINT        IDENTITY(1, 1) NOT NULL,
    [ISBN13]          NVARCHAR(20)  NOT NULL,
    [Title]           NVARCHAR(250) NOT NULL,
    [Authors]         NVARCHAR(250) NOT NULL,
    [Publisher]       NVARCHAR(150) NULL,
    [PublicationYear] INT           NULL,
    [Category]        NVARCHAR(80)  NOT NULL,
    [DepartmentId]    BIGINT        NULL,
    [ShelfLocation]   NVARCHAR(64)  NOT NULL CONSTRAINT [DF_lib_Books_Shelf] DEFAULT (N'GEN-RACK-01'),
    [ReplacementCostInr] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_lib_Books_Cost] DEFAULT (500.00),
    [IsActive]        BIT           NOT NULL CONSTRAINT [DF_lib_Books_IsActive] DEFAULT (1),
    [CreatedAtUtc]    DATETIME2(3)  NOT NULL CONSTRAINT [DF_lib_Books_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]    DATETIME2(3)  NOT NULL CONSTRAINT [DF_lib_Books_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_lib_Books] PRIMARY KEY CLUSTERED ([BookId] ASC),
    CONSTRAINT [UQ_lib_Books_ISBN13] UNIQUE ([ISBN13]),
    CONSTRAINT [FK_lib_Books_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId])
);
GO

CREATE NONCLUSTERED INDEX [IX_lib_Books_Category_Title]
    ON [lib].[Books] ([Category], [Title])
    WHERE [IsActive] = 1;
GO
