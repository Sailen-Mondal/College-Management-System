-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Yearly partition function (2025-2032) supporting 7-year statutory retention for [audit].[AuditLog].

CREATE PARTITION FUNCTION [PF_AuditLog_Yearly] (DATETIME2(7))
AS RANGE RIGHT FOR VALUES
(
    '2025-01-01T00:00:00.0000000',
    '2026-01-01T00:00:00.0000000',
    '2027-01-01T00:00:00.0000000',
    '2028-01-01T00:00:00.0000000',
    '2029-01-01T00:00:00.0000000',
    '2030-01-01T00:00:00.0000000',
    '2031-01-01T00:00:00.0000000',
    '2032-01-01T00:00:00.0000000'
);
GO
