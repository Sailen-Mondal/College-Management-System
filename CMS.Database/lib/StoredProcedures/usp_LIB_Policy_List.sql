-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists Library borrowing policies per member type (FR-LIB-02).

CREATE PROCEDURE [lib].[usp_LIB_Policy_List]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [PolicyId],
        [MemberType],
        [MaxBooksAllowed],
        [LoanDays],
        [MaxRenewals],
        [FinePerDayInr],
        [GraceDays],
        [IsActive],
        [UpdatedAtUtc]
    FROM [lib].[BorrowingPolicies]
    ORDER BY [MemberType] ASC;
END;
GO
