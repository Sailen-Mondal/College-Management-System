-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Program regulations defining attendance thresholds and pass criteria (FR-MST-03).

CREATE TABLE [mst].[Regulations]
(
    [RegulationId]          BIGINT        IDENTITY(1, 1) NOT NULL,
    [ProgramId]             BIGINT        NOT NULL,
    [RegulationCode]        NVARCHAR(32)  NOT NULL,
    [RegulationName]        NVARCHAR(150) NOT NULL,
    [EffectiveFromYear]     INT           NOT NULL,
    [MinAttendancePercent]  DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_mst_Regulations_MinAttendance] DEFAULT (75.00),
    [CondonationMinPercent] DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_mst_Regulations_CondonationMin] DEFAULT (65.00),
    [PassMinTotalPercent]   DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_mst_Regulations_PassMin] DEFAULT (40.00),
    [IsActive]              BIT           NOT NULL CONSTRAINT [DF_mst_Regulations_IsActive] DEFAULT (1),
    [CreatedAtUtc]          DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_Regulations_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_mst_Regulations] PRIMARY KEY CLUSTERED ([RegulationId] ASC),
    CONSTRAINT [FK_mst_Regulations_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId]),
    CONSTRAINT [UQ_mst_Regulations_Code] UNIQUE NONCLUSTERED ([RegulationCode] ASC),
    CONSTRAINT [CK_mst_Regulations_Thresholds] CHECK ([CondonationMinPercent] >= 0 AND [CondonationMinPercent] <= [MinAttendancePercent] AND [MinAttendancePercent] <= 100),
    CONSTRAINT [CK_mst_Regulations_PassMin] CHECK ([PassMinTotalPercent] >= 0 AND [PassMinTotalPercent] <= 100)
);
GO
