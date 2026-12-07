-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Master Student Information System (SIS) record with APAAR/ABC ID, masked PII, and lifecycle status (FR-STU-01..04).

CREATE TABLE [sis].[Students]
(
    [StudentId]           BIGINT        IDENTITY(1, 1) NOT NULL,
    [EnrolmentNo]         NVARCHAR(32)  NOT NULL,
    [RollNo]              NVARCHAR(32)  NULL,
    [ApaarAbcId]          NVARCHAR(12)  NULL,
    [UserId]              BIGINT        NULL,
    [AcademicYearId]      BIGINT        NOT NULL,
    [ProgramId]           BIGINT        NOT NULL,
    [SectionId]           BIGINT        NULL,
    [CurrentSemester]     INT           NOT NULL CONSTRAINT [DF_sis_Students_Sem] DEFAULT (1),
    [FullName]            NVARCHAR(150) NOT NULL,
    [DateOfBirth]         DATE          NOT NULL,
    [Gender]              NVARCHAR(16)  NOT NULL,
    [AdmissionCategory]   NVARCHAR(24)  NOT NULL CONSTRAINT [DF_sis_Students_Cat] DEFAULT (N'General'),
    [Email]               NVARCHAR(256) NOT NULL,
    [Mobile]              NVARCHAR(20)  NOT NULL,
    [GuardianName]        NVARCHAR(150) NULL,
    [GuardianMobile]      NVARCHAR(20)  NULL,
    [MaskedAadhaar]       NVARCHAR(20)  NULL,
    [AadhaarHashHex]      NVARCHAR(64)  NULL,
    [AddressLine]         NVARCHAR(250) NULL,
    [City]                NVARCHAR(80)  NULL,
    [State]               NVARCHAR(80)  NULL,
    [Status]              NVARCHAR(24)  NOT NULL CONSTRAINT [DF_sis_Students_Status] DEFAULT (N'Active'),
    [SourceApplicationId] BIGINT        NULL,
    [IsActive]            BIT           NOT NULL CONSTRAINT [DF_sis_Students_IsActive] DEFAULT (1),
    [CreatedAtUtc]        DATETIME2(3)  NOT NULL CONSTRAINT [DF_sis_Students_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]        DATETIME2(3)  NOT NULL CONSTRAINT [DF_sis_Students_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_sis_Students] PRIMARY KEY CLUSTERED ([StudentId] ASC),
    CONSTRAINT [UQ_sis_Students_EnrolmentNo] UNIQUE ([EnrolmentNo]),
    CONSTRAINT [FK_sis_Students_Year] FOREIGN KEY ([AcademicYearId]) REFERENCES [mst].[AcademicYears] ([AcademicYearId]),
    CONSTRAINT [FK_sis_Students_Program] FOREIGN KEY ([ProgramId]) REFERENCES [mst].[Programs] ([ProgramId]),
    CONSTRAINT [FK_sis_Students_Section] FOREIGN KEY ([SectionId]) REFERENCES [mst].[Sections] ([SectionId]),
    CONSTRAINT [CK_sis_Students_Status] CHECK ([Status] IN (N'Active', N'Detained', N'Transferred', N'Dropped', N'PassedOut'))
);
GO

CREATE NONCLUSTERED INDEX [IX_sis_Students_Program_Sem_Sec]
    ON [sis].[Students] ([ProgramId], [AcademicYearId], [CurrentSemester], [SectionId], [Status]);
GO
