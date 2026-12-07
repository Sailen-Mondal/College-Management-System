-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Computes executive KPI summary metrics across Admissions, SIS, Faculty, Fees, Library, Hostel, and Exams (FR-RPT-01).

CREATE PROCEDURE [audit].[usp_RPT_KpiSummary_Get]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        (SELECT COUNT(*) FROM [sis].[Students] WHERE [Status] = N'Active') AS [ActiveStudents],
        (SELECT COUNT(*) FROM [adm].[Applications]) AS [TotalApplications],
        (SELECT COUNT(*) FROM [adm].[Applications] WHERE [ScrutinyStatus] = N'Admitted') AS [AdmittedApplications],
        (SELECT COUNT(*) FROM [fac].[FacultyProfiles] WHERE [EmploymentStatus] = N'Active') AS [ActiveFaculty],
        ISNULL((SELECT SUM([AmountInr]) FROM [fee].[FeePayments] WHERE [ClearanceStatus] = N'Cleared'), 0.00) AS [TotalFeeCollectedInr],
        ISNULL((SELECT SUM([AmountInr] - [ConcessionAmountInr] - [PaidAmountInr]) FROM [fee].[StudentFeeDemands] WHERE [DemandStatus] IN (N'Pending', N'Partial')), 0.00) AS [TotalFeeOutstandingInr],
        (SELECT COUNT(*) FROM [lib].[BookLoans] WHERE [LoanStatus] = N'Active') AS [ActiveLibraryLoans],
        (SELECT COUNT(*) FROM [ht].[HostelAllocations] WHERE [AllocationStatus] = N'Active') AS [ActiveHostelResidents],
        (SELECT COUNT(*) FROM [exam].[StudentSemesterResults] WHERE [IsPublished] = 1) AS [PublishedResultsCount];
END;
GO
