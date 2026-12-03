-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores college bus transport routes and default term fees (FR-TRN-01, FR-TRN-02).

CREATE TABLE [ht].[TransportRoutes]
(
    [RouteId]            BIGINT         IDENTITY(1, 1) NOT NULL,
    [RouteCode]          NVARCHAR(24)   NOT NULL,
    [RouteName]          NVARCHAR(150)  NOT NULL,
    [StartPoint]         NVARCHAR(120)  NOT NULL,
    [EndPoint]           NVARCHAR(120)  NOT NULL,
    [DefaultTermFeeInr]  DECIMAL(10, 2) NOT NULL,
    [IsActive]           BIT            NOT NULL CONSTRAINT [DF_ht_Routes_IsActive] DEFAULT (1),
    [UpdatedAtUtc]       DATETIME2(3)   NOT NULL CONSTRAINT [DF_ht_Routes_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_ht_TransportRoutes] PRIMARY KEY CLUSTERED ([RouteId] ASC),
    CONSTRAINT [UQ_ht_TransportRoutes_Code] UNIQUE ([RouteCode])
);
GO
