-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a Library borrowing policy for a member type (FR-LIB-02, FR-LIB-03).

CREATE PROCEDURE [lib].[usp_LIB_Policy_Upsert]
    @MemberType      NVARCHAR(32),
    @MaxBooksAllowed INT,
    @LoanDays        INT,
    @MaxRenewals     INT,
    @FinePerDayInr   DECIMAL(8, 2),
    @GraceDays       INT = 0,
    @IsActive        BIT = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE INTO [lib].[BorrowingPolicies] AS target
    USING (SELECT @MemberType AS [MemberType]) AS src
    ON target.[MemberType] = src.[MemberType]
    WHEN MATCHED THEN
        UPDATE SET
            [MaxBooksAllowed] = @MaxBooksAllowed,
            [LoanDays]        = @LoanDays,
            [MaxRenewals]     = @MaxRenewals,
            [FinePerDayInr]   = @FinePerDayInr,
            [GraceDays]       = @GraceDays,
            [IsActive]        = @IsActive,
            [UpdatedAtUtc]    = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN
        INSERT ([MemberType], [MaxBooksAllowed], [LoanDays], [MaxRenewals], [FinePerDayInr], [GraceDays], [IsActive])
        VALUES (@MemberType, @MaxBooksAllowed, @LoanDays, @MaxRenewals, @FinePerDayInr, @GraceDays, @IsActive);

    SELECT TOP (1) [PolicyId]
    FROM [lib].[BorrowingPolicies]
    WHERE [MemberType] = @MemberType;
END;
GO
