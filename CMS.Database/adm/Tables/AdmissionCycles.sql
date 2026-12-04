-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores program admission cycles and category reservation seat matrices (FR-ADM-01, FR-ADM-05).

CREATE TABLE [adm].[AdmissionCycles]
(
    [CycleId]           BIGINT         IDENTITY(1, 1) NOT NULL,
    [AcademicYearId]    BIGINT         NOT NULL,
    [ProgramId]         BIGINT         NOT NULL,
    [CycleCode]         NVARCHAR(32)   NOT NULL,
    [Title]             NVARCHAR(150)  NOT NULL,
    [OpenDate]          DATE           NOT NULL,
    [CloseDate]         DATE           NOT NULL,
    [ApplicationFeeInr] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_adm_Cycles_Fee] DEFAULT (500.00),
    [TotalIntake]       INT            NOT NULL,
    [GeneralSeats]      INT            NOT NULL,
    [ObcNclSeats]       INT            NOT NULL,
    [ScSeats]           INT            NOT NULL,
    [StSeats]           INT            NOT NULL,
    [EwsSeats]          INT            NOT NULL,
    [IsActive]          BIT            NOT NULL CONSTRAINT [DF_adm_Cycles_IsActive] DEFAULT (1),
    [UpdatedAtUtc]      DATETIME2(3)   NOT NULL CONSTRAINT [DF_adm_Cycles_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_adm_AdmissionCycles] PRIMARY KEY CLUSTERED ([CycleId] ASC),
    CONSTRAINT [UQ_adm_AdmissionCycles_Code] UNIQUE ([CycleCode]),
    CONSTRAINT [FK_adm_Cycles_Year] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_adm_Cycles_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId]),
    CONSTRAINT [CK_adm_Cycles_Seats] CHECK ([TotalIntake] > 0 AND ([GeneralSeats] + [ObcNclSeats] + [ScSeats] + [StSeats] + [EwsSeats]) <= [TotalIntake])
);
GO
