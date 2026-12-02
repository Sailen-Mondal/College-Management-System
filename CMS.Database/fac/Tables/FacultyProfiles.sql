-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores faculty and staff employee profiles, qualifications, designation, department, and workload limits (FR-FAC-01).

CREATE TABLE [fac].[FacultyProfiles]
(
    [FacultyId]        BIGINT        IDENTITY(1, 1) NOT NULL,
    [UserId]           BIGINT        NULL,
    [DepartmentId]     BIGINT        NOT NULL,
    [EmployeeCode]     NVARCHAR(32)  NOT NULL,
    [FirstName]        NVARCHAR(80)  NOT NULL,
    [LastName]         NVARCHAR(80)  NULL,
    [FullName]         NVARCHAR(200) NOT NULL,
    [Email]            NVARCHAR(256) NOT NULL,
    [Phone]            NVARCHAR(24)  NULL,
    [Gender]           NVARCHAR(20)  NULL,
    [DateOfBirth]      DATE          NULL,
    [DateOfJoining]    DATE          NOT NULL,
    [Designation]      NVARCHAR(80)  NOT NULL,
    [EmploymentType]   NVARCHAR(32)  NOT NULL CONSTRAINT [DF_fac_FacultyProfiles_EmpType] DEFAULT (N'Permanent'),
    [Qualification]    NVARCHAR(200) NOT NULL,
    [Specialization]   NVARCHAR(200) NULL,
    [ExperienceYears]  DECIMAL(4, 1) NOT NULL CONSTRAINT [DF_fac_FacultyProfiles_Exp] DEFAULT (0.0),
    [MaxWeeklyHours]   INT           NOT NULL CONSTRAINT [DF_fac_FacultyProfiles_MaxHours] DEFAULT (18),
    [IsHod]            BIT           NOT NULL CONSTRAINT [DF_fac_FacultyProfiles_IsHod] DEFAULT (0),
    [EmploymentStatus] NVARCHAR(24)  NOT NULL CONSTRAINT [DF_fac_FacultyProfiles_Status] DEFAULT (N'Active'),
    [OfficeRoom]       NVARCHAR(64)  NULL,
    [CreatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_FacultyProfiles_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_fac_FacultyProfiles_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_fac_FacultyProfiles] PRIMARY KEY CLUSTERED ([FacultyId] ASC),
    CONSTRAINT [FK_fac_FacultyProfiles_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [UQ_fac_FacultyProfiles_EmployeeCode] UNIQUE NONCLUSTERED ([EmployeeCode] ASC),
    CONSTRAINT [UQ_fac_FacultyProfiles_Email] UNIQUE NONCLUSTERED ([Email] ASC),
    CONSTRAINT [CK_fac_FacultyProfiles_EmpType] CHECK ([EmploymentType] IN (N'Permanent', N'Contract', N'Visiting', N'Guest')),
    CONSTRAINT [CK_fac_FacultyProfiles_Status] CHECK ([EmploymentStatus] IN (N'Active', N'OnLeave', N'Sabbatical', N'Resigned', N'Retired', N'Suspended')),
    CONSTRAINT [CK_fac_FacultyProfiles_Exp] CHECK ([ExperienceYears] >= 0 AND [ExperienceYears] <= 70),
    CONSTRAINT [CK_fac_FacultyProfiles_MaxHours] CHECK ([MaxWeeklyHours] >= 0 AND [MaxWeeklyHours] <= 60)
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_fac_FacultyProfiles_UserId]
    ON [fac].[FacultyProfiles] ([UserId] ASC)
    WHERE ([UserId] IS NOT NULL);
GO

CREATE NONCLUSTERED INDEX [IX_fac_FacultyProfiles_DepartmentStatus]
    ON [fac].[FacultyProfiles] ([DepartmentId] ASC, [EmploymentStatus] ASC)
    INCLUDE ([EmployeeCode], [FullName], [Designation], [MaxWeeklyHours], [IsHod]);
GO
