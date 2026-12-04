-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Defines fee structures by academic year, program, semester, and INR fee head (FR-FEE-01, FR-FEE-06).

CREATE TABLE [fee].[FeeStructures]
(
    [StructureId]         BIGINT         IDENTITY(1, 1) NOT NULL,
    [AcademicYearId]      BIGINT         NOT NULL,
    [ProgramId]           BIGINT         NOT NULL,
    [SemesterNumber]      INT            NOT NULL,
    [FeeCategory]         NVARCHAR(32)   NOT NULL,
    [FeeHeadCode]         NVARCHAR(32)   NOT NULL,
    [FeeHeadName]         NVARCHAR(150)  NOT NULL,
    [AmountInr]           DECIMAL(12, 2) NOT NULL,
    [InstallmentsAllowed] INT            NOT NULL CONSTRAINT [DF_fee_Structures_Inst] DEFAULT (1),
    [DueDate]             DATE           NOT NULL,
    [LateFinePerDayInr]   DECIMAL(8, 2)  NOT NULL CONSTRAINT [DF_fee_Structures_Fine] DEFAULT (25.00),
    [IsActive]            BIT            NOT NULL CONSTRAINT [DF_fee_Structures_IsActive] DEFAULT (1),
    [UpdatedAtUtc]        DATETIME2(3)   NOT NULL CONSTRAINT [DF_fee_Structures_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fee_FeeStructures] PRIMARY KEY CLUSTERED ([StructureId] ASC),
    CONSTRAINT [UQ_fee_FeeStructures_Head] UNIQUE ([AcademicYearId], [ProgramId], [SemesterNumber], [FeeHeadCode]),
    CONSTRAINT [FK_fee_Structures_Year] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_fee_Structures_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId]),
    CONSTRAINT [CK_fee_Structures_Category] CHECK ([FeeCategory] IN (N'Tuition', N'Exam', N'Hostel', N'Transport', N'Library', N'Misc'))
);
GO
