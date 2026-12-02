-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores institution profile, statutory codes, display localization defaults, and logo path (FR-MST-04).

CREATE TABLE [mst].[InstitutionProfile]
(
    [InstitutionId]     BIGINT        IDENTITY(1, 1) NOT NULL,
    [InstitutionCode]   NVARCHAR(32)  NOT NULL,
    [InstitutionName]   NVARCHAR(200) NOT NULL,
    [ShortName]         NVARCHAR(64)  NULL,
    [AffiliationNo]     NVARCHAR(64)  NULL,
    [AicteCode]         NVARCHAR(64)  NULL,
    [WebsiteUrl]        NVARCHAR(256) NULL,
    [Email]             NVARCHAR(256) NULL,
    [Phone]             NVARCHAR(32)  NULL,
    [AddressLine1]      NVARCHAR(256) NULL,
    [City]              NVARCHAR(100) NULL,
    [State]             NVARCHAR(100) NULL,
    [PinCode]           NVARCHAR(16)  NULL,
    [LogoRelativePath]  NVARCHAR(260) NULL,
    [DefaultCurrency]   NVARCHAR(8)   NOT NULL CONSTRAINT [DF_mst_InstitutionProfile_Currency] DEFAULT (N'INR'),
    [DateDisplayFormat] NVARCHAR(32)  NOT NULL CONSTRAINT [DF_mst_InstitutionProfile_DateFmt] DEFAULT (N'dd-MMM-yyyy'),
    [UpdatedAtUtc]      DATETIME2(3)  NOT NULL CONSTRAINT [DF_mst_InstitutionProfile_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedByUserId]   BIGINT        NULL,
    CONSTRAINT [PK_mst_InstitutionProfile] PRIMARY KEY CLUSTERED ([InstitutionId] ASC),
    CONSTRAINT [UQ_mst_InstitutionProfile_Code] UNIQUE NONCLUSTERED ([InstitutionCode] ASC)
);
GO
