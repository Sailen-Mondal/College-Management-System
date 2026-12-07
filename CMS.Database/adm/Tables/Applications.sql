-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores online admission applications, fee payment state, merit ranking, and scrutiny workflow (FR-ADM-01..07).

CREATE TABLE [adm].[Applications]
(
    [ApplicationId]     BIGINT         IDENTITY(1, 1) NOT NULL,
    [ApplicationNo]     NVARCHAR(32)   NOT NULL,
    [CycleId]           BIGINT         NOT NULL,
    [ProgramId]         BIGINT         NOT NULL,
    [AcademicYearId]    BIGINT         NOT NULL,
    [FullName]          NVARCHAR(150)  NOT NULL,
    [DateOfBirth]       DATE           NOT NULL,
    [Gender]            NVARCHAR(16)   NOT NULL,
    [Category]          NVARCHAR(24)   NOT NULL CONSTRAINT [DF_adm_App_Cat] DEFAULT (N'General'),
    [IsPwD]             BIT            NOT NULL CONSTRAINT [DF_adm_App_Pwd] DEFAULT (0),
    [Email]             NVARCHAR(256)  NOT NULL,
    [Mobile]            NVARCHAR(20)   NOT NULL,
    [GuardianName]      NVARCHAR(150)  NULL,
    [GuardianMobile]    NVARCHAR(20)   NULL,
    [AddressLine]       NVARCHAR(250)  NULL,
    [City]              NVARCHAR(80)   NULL,
    [State]             NVARCHAR(80)   NULL,
    [TwelfthPercent]    DECIMAL(5, 2)  NOT NULL,
    [EntranceScore]     DECIMAL(6, 2)  NOT NULL CONSTRAINT [DF_adm_App_Entrance] DEFAULT (0.00),
    [MeritIndexScore]   DECIMAL(7, 2)  NOT NULL,
    [PaymentStatus]     NVARCHAR(24)   NOT NULL CONSTRAINT [DF_adm_App_Payment] DEFAULT (N'Pending'),
    [PaymentReference]  NVARCHAR(64)   NULL,
    [FeePaidAtUtc]      DATETIME2(3)   NULL,
    [ScrutinyStatus]    NVARCHAR(24)   NOT NULL CONSTRAINT [DF_adm_App_Scrutiny] DEFAULT (N'Submitted'),
    [AllocatedCategory] NVARCHAR(24)   NULL,
    [MeritRank]         INT            NULL,
    [EnrolledStudentId] BIGINT         NULL,
    [EnrolmentNo]       NVARCHAR(32)   NULL,
    [RejectionReason]   NVARCHAR(300)  NULL,
    [SubmittedAtUtc]    DATETIME2(3)   NOT NULL CONSTRAINT [DF_adm_App_SubmittedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]      DATETIME2(3)   NOT NULL CONSTRAINT [DF_adm_App_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_adm_Applications] PRIMARY KEY CLUSTERED ([ApplicationId] ASC),
    CONSTRAINT [UQ_adm_Applications_No] UNIQUE ([ApplicationNo]),
    CONSTRAINT [FK_adm_App_Cycle] FOREIGN KEY ([CycleId]) REFERENCES [adm].[AdmissionCycles] ([CycleId]),
    CONSTRAINT [FK_adm_App_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId]),
    CONSTRAINT [CK_adm_App_Category] CHECK ([Category] IN (N'General', N'OBC-NCL', N'SC', N'ST', N'EWS')),
    CONSTRAINT [CK_adm_App_Payment] CHECK ([PaymentStatus] IN (N'Pending', N'Paid')),
    CONSTRAINT [CK_adm_App_Scrutiny] CHECK ([ScrutinyStatus] IN (N'Submitted', N'Verified', N'Shortlisted', N'Admitted', N'Rejected', N'Withdrawn'))
);
GO

CREATE NONCLUSTERED INDEX [IX_adm_Applications_Cycle_Status]
    ON [adm].[Applications] ([CycleId], [ScrutinyStatus], [MeritIndexScore] DESC);
GO
