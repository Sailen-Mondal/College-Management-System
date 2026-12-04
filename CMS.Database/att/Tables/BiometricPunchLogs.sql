-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores staff biometric punch records with 60-second debounce deduplication support (FR-ATT-06).

CREATE TABLE [att].[BiometricPunchLogs]
(
    [PunchLogId]   BIGINT        IDENTITY(1, 1) NOT NULL,
    [FacultyId]    BIGINT        NULL,
    [EmployeeCode] NVARCHAR(32)  NOT NULL,
    [DeviceId]     NVARCHAR(64)  NOT NULL,
    [PunchTimeUtc] DATETIME2(3)  NOT NULL,
    [Direction]    NVARCHAR(16)  NOT NULL CONSTRAINT [DF_att_Biometric_Direction] DEFAULT (N'IN'),
    [SourceFormat] NVARCHAR(32)  NOT NULL CONSTRAINT [DF_att_Biometric_Source] DEFAULT (N'CSV'),
    [ImportedAtUtc] DATETIME2(3) NOT NULL CONSTRAINT [DF_att_Biometric_ImportedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_att_BiometricPunchLogs] PRIMARY KEY CLUSTERED ([PunchLogId] ASC),
    CONSTRAINT [FK_att_Biometric_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [CK_att_Biometric_Direction] CHECK ([Direction] IN (N'IN', N'OUT'))
);
GO

CREATE NONCLUSTERED INDEX [IX_att_Biometric_Debounce]
    ON [att].[BiometricPunchLogs] ([EmployeeCode] ASC, [PunchTimeUtc] DESC);
GO
