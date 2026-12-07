-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Aggregates admission funnel analytics by cycle, program, and category (FR-ADM-08).

CREATE PROCEDURE [adm].[usp_ADM_Analytics_GetSummary]
    @AcademicYearId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.[CycleId],
        c.[CycleCode],
        p.[ProgramCode],
        a.[Category],
        COUNT(*) AS [TotalApplications],
        SUM(CASE WHEN a.[PaymentStatus] = N'Paid' THEN 1 ELSE 0 END) AS [PaidCount],
        SUM(CASE WHEN a.[ScrutinyStatus] = N'Verified' THEN 1 ELSE 0 END) AS [VerifiedCount],
        SUM(CASE WHEN a.[ScrutinyStatus] = N'Shortlisted' THEN 1 ELSE 0 END) AS [ShortlistedCount],
        SUM(CASE WHEN a.[ScrutinyStatus] = N'Admitted' THEN 1 ELSE 0 END) AS [AdmittedCount],
        SUM(CASE WHEN a.[ScrutinyStatus] = N'Rejected' THEN 1 ELSE 0 END) AS [RejectedCount]
    FROM [adm].[Applications] AS a
    INNER JOIN [adm].[AdmissionCycles] AS c ON c.[CycleId] = a.[CycleId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = a.[ProgramId]
    WHERE (@AcademicYearId IS NULL OR c.[AcademicYearId] = @AcademicYearId)
    GROUP BY c.[CycleId], c.[CycleCode], p.[ProgramCode], a.[Category]
    ORDER BY c.[CycleCode] ASC, p.[ProgramCode] ASC, a.[Category] ASC;
END;
GO
