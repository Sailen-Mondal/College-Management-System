-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists DPDP Act 2023 erasure requests and processing status (NFR-05, FR-RPT-03).

CREATE PROCEDURE [audit].[usp_DPDP_Erasure_List]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [ErasureRequestId],
        [StudentId],
        [EnrolmentNo],
        [Reason],
        [Status],
        [ProcessedByUserId],
        [ProcessedAtUtc],
        [CreatedAtUtc]
    FROM [audit].[DpdpErasureRequests]
    ORDER BY [CreatedAtUtc] DESC;
END;
GO
