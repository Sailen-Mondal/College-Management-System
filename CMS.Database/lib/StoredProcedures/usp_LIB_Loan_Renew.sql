-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Renews an active book loan if renewal cap is not reached and no other member holds a reservation (FR-LIB-02).

CREATE PROCEDURE [lib].[usp_LIB_Loan_Renew]
    @LoanId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @BookId BIGINT;
    DECLARE @MemberId BIGINT;
    DECLARE @MemberType NVARCHAR(32);
    DECLARE @LoanStatus NVARCHAR(24);
    DECLARE @RenewalCount INT;
    DECLARE @CurrentDueUtc DATETIME2(3);
    DECLARE @MaxRenewals INT = 1;
    DECLARE @LoanDays INT = 14;

    BEGIN TRAN;

    SELECT TOP (1)
        @BookId        = l.[BookId],
        @MemberId      = l.[MemberId],
        @MemberType    = m.[MemberType],
        @LoanStatus    = l.[LoanStatus],
        @RenewalCount  = l.[RenewalCount],
        @CurrentDueUtc = l.[DueDateUtc]
    FROM [lib].[BookLoans] AS l WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN [lib].[LibraryMembers] AS m ON m.[MemberId] = l.[MemberId]
    WHERE l.[LoanId] = @LoanId;

    IF @BookId IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Loan record was not found.' AS [ResultMessage], CAST(NULL AS DATETIME2(3)) AS [NewDueDateUtc], 0 AS [RenewalCount];
        RETURN;
    END

    IF @LoanStatus <> N'Active'
    BEGIN
        ROLLBACK TRAN;
        SELECT -2 AS [ResultCode], N'Only active loans can be renewed.' AS [ResultMessage], CAST(NULL AS DATETIME2(3)) AS [NewDueDateUtc], @RenewalCount AS [RenewalCount];
        RETURN;
    END

    SELECT TOP (1)
        @MaxRenewals = [MaxRenewals],
        @LoanDays    = [LoanDays]
    FROM [lib].[BorrowingPolicies]
    WHERE [MemberType] = @MemberType AND [IsActive] = 1;

    IF @RenewalCount >= @MaxRenewals
    BEGIN
        ROLLBACK TRAN;
        SELECT -6 AS [ResultCode], N'Maximum renewal limit has been reached for this loan.' AS [ResultMessage], CAST(NULL AS DATETIME2(3)) AS [NewDueDateUtc], @RenewalCount AS [RenewalCount];
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM [lib].[BookReservations]
        WHERE [BookId] = @BookId
          AND [MemberId] <> @MemberId
          AND [Status] IN (N'Pending', N'ReadyForPickup')
    )
    BEGIN
        ROLLBACK TRAN;
        SELECT -5 AS [ResultCode], N'Renewal denied because another member has an active reservation for this title.' AS [ResultMessage], CAST(NULL AS DATETIME2(3)) AS [NewDueDateUtc], @RenewalCount AS [RenewalCount];
        RETURN;
    END

    DECLARE @BaseUtc DATETIME2(3) = CASE WHEN @CurrentDueUtc > SYSUTCDATETIME() THEN @CurrentDueUtc ELSE SYSUTCDATETIME() END;
    DECLARE @NewDueUtc DATETIME2(3) = DATEADD(DAY, @LoanDays, @BaseUtc);

    UPDATE [lib].[BookLoans]
    SET
        [DueDateUtc]   = @NewDueUtc,
        [RenewalCount] = @RenewalCount + 1,
        [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [LoanId] = @LoanId;

    COMMIT TRAN;

    SELECT
        0 AS [ResultCode],
        N'Loan renewed successfully.' AS [ResultMessage],
        @NewDueUtc AS [NewDueDateUtc],
        (@RenewalCount + 1) AS [RenewalCount];
END;
GO
