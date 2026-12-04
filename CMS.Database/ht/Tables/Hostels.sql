-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores campus hostel buildings, wardens, and monthly hostel/mess fee tariffs (FR-HST-01, FR-HST-02).

CREATE TABLE [ht].[Hostels]
(
    [HostelId]            BIGINT         IDENTITY(1, 1) NOT NULL,
    [HostelCode]          NVARCHAR(24)   NOT NULL,
    [HostelName]          NVARCHAR(150)  NOT NULL,
    [HostelType]          NVARCHAR(16)   NOT NULL,
    [WardenName]          NVARCHAR(120)  NOT NULL,
    [ContactPhone]        NVARCHAR(20)   NOT NULL,
    [MonthlyHostelFeeInr] DECIMAL(10, 2) NOT NULL,
    [MonthlyMessFeeInr]   DECIMAL(10, 2) NOT NULL,
    [IsActive]            BIT            NOT NULL CONSTRAINT [DF_ht_Hostels_IsActive] DEFAULT (1),
    [UpdatedAtUtc]        DATETIME2(3)   NOT NULL CONSTRAINT [DF_ht_Hostels_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ht_Hostels] PRIMARY KEY CLUSTERED ([HostelId] ASC),
    CONSTRAINT [UQ_ht_Hostels_Code] UNIQUE ([HostelCode]),
    CONSTRAINT [CK_ht_Hostels_Type] CHECK ([HostelType] IN (N'Boys', N'Girls', N'CoEd'))
);
GO
