-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores boarding stops per transport route with stop-wise term fee tariffs (FR-TRN-01, FR-TRN-02).

CREATE TABLE [ht].[TransportStops]
(
    [StopId]          BIGINT         IDENTITY(1, 1) NOT NULL,
    [RouteId]         BIGINT         NOT NULL,
    [StopName]        NVARCHAR(120)  NOT NULL,
    [StopOrder]       INT            NOT NULL,
    [PickupTimeLabel] NVARCHAR(24)   NOT NULL,
    [TermFeeInr]      DECIMAL(10, 2) NOT NULL,
    CONSTRAINT [PK_ht_TransportStops] PRIMARY KEY CLUSTERED ([StopId] ASC),
    CONSTRAINT [UQ_ht_TransportStops_Name] UNIQUE ([RouteId], [StopName]),
    CONSTRAINT [FK_ht_TransportStops_Route] FOREIGN KEY ([RouteId]) REFERENCES [ht].[TransportRoutes] ([RouteId])
);
GO
