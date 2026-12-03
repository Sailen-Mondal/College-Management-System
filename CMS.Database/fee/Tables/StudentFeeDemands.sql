-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores generated student fee demands/invoices across tuition, exam, library, hostel, and transport (FR-FEE-02).

CREATE TABLE [fee].[StudentFeeDemands]
(
    [DemandId]            BIGINT         IDENTITY(1, 1) NOT NULL,
    [DemandNo]            NVARCHAR(40)   NOT NULL,
    [AcademicYearId]      BIGINT         NOT NULL,
    [SemesterNumber]      INT            NOT NULL,
    [StudentId]           BIGINT         NOT NULL,
    [EnrolmentNo]         NVARCHAR(32)   NOT NULL,
    [StudentName]         NVARCHAR(150)  NOT NULL,
    [FeeCategory]         NVARCHAR(32)   NOT NULL,
    [FeeHeadCode]         NVARCHAR(32)   NOT NULL,
    [SourceModule]        NVARCHAR(32)   NOT NULL CONSTRAINT [DF_fee_Demands_Source] DEFAULT (N'Structure'),
    [SourceRecordId]      BIGINT         NULL,
    [Description]         NVARCHAR(250)  NOT NULL,
    [AmountInr]           DECIMAL(12, 2) NOT NULL,
    [ConcessionAmountInr] DECIMAL(12, 2) NOT NULL CONSTRAINT [DF_fee_Demands_Concession] DEFAULT (0.00),
    [PaidAmountInr]       DECIMAL(12, 2) NOT NULL CONSTRAINT [DF_fee_Demands_Paid] DEFAULT (0.00),
    [DueDate]             DATE           NOT NULL,
    [DemandStatus]        NVARCHAR(24)   NOT NULL CONSTRAINT [DF_fee_Demands_Status] DEFAULT (N'Pending'),
    [CreatedAtUtc]        DATETIME2(3)   NOT NULL CONSTRAINT [DF_fee_Demands_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]        DATETIME2(3)   NOT NULL CONSTRAINT [DF_fee_Demands_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fee_StudentFeeDemands] PRIMARY KEY CLUSTERED ([DemandId] ASC),
    CONSTRAINT [UQ_fee_StudentFeeDemands_No] UNIQUE ([DemandNo]),
    CONSTRAINT [FK_fee_Demands_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId]),
    CONSTRAINT [CK_fee_Demands_Status] CHECK ([DemandStatus] IN (N'Pending', N'Partial', N'Paid', N'Waived', N'Cancelled'))
);
GO

CREATE NONCLUSTERED INDEX [IX_fee_Demands_Student_Status]
    ON [fee].[StudentFeeDemands] ([StudentId], [DemandStatus], [DueDate]);
GO
