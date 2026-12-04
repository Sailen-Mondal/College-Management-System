-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Atomically issues a barcoded copy to a borrower verifying active membership, borrowing limit, and reservation holds (FR-LIB-02).

CREATE PROCEDURE [lib].[usp_LIB_Loan_Issue]
    @MemberId       BIGINT,
    @CopyId         BIGINT        = NULL,
    @Barcode        NVARCHAR(48)  = NULL,
    @IssuedByUserId BIGINT        = NULL,
    @IssuedAtUtc    DATETIME2(3)  = NULL,
    @Remarks        NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = ISNULL(@IssuedAtUtc, SYSUTCDATETIME());
    DECLARE @ResolvedCopyId BIGINT;
    DECLARE @BookId BIGINT;
    DECLARE @CopyStatus NVARCHAR(32);
    DECLARE @BookTitle NVARCHAR(250);
    DECLARE @MemberType NVARCHAR(32);
    DECLARE @MemberBlocked BIT;
    DECLARE @MemberActive BIT;
    DECLARE @MaxBooks INT = 0;
    DECLARE @LoanDays INT = 14;
    DECLARE @ActiveCount INT = 0;

    BEGIN TRAN;

    SELECT TOP (1)
        @MemberType    = m.[MemberType],
        @MemberBlocked = m.[IsBlocked],
        @MemberActive  = m.[IsActive]
    FROM [lib].[LibraryMembers] AS m WITH (UPDLOCK, HOLDLOCK)
    WHERE m.[MemberId] = @MemberId;

    IF @MemberType IS NULL OR @MemberActive = 0
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Library member not found or inactive.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [LoanId], CAST(NULL AS DATETIME2(3)) AS [DueDateUtc], CAST(NULL AS NVARCHAR(250)) AS [BookTitle];
        RETURN;
    END

    IF @MemberBlocked = 1
    BEGIN
        ROLLBACK TRAN;
        SELECT -3 AS [ResultCode], N'Member borrowing privileges are currently blocked.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [LoanId], CAST(NULL AS DATETIME2(3)) AS [DueDateUtc], CAST(NULL AS NVARCHAR(250)) AS [BookTitle];
        RETURN;
    END

    SELECT TOP (1)
        @ResolvedCopyId = bc.[CopyId],
        @BookId         = bc.[BookId],
        @CopyStatus     = bc.[CopyStatus],
        @BookTitle      = b.[Title]
    FROM [lib].[BookCopies] AS bc WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN [lib].[Books] AS b ON b.[BookId] = bc.[BookId]
    WHERE ((@CopyId IS NOT NULL AND bc.[CopyId] = @CopyId) OR (@CopyId IS NULL AND @Barcode IS NOT NULL AND bc.[Barcode] = @Barcode));

    IF @ResolvedCopyId IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Requested book copy or barcode was not found.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [LoanId], CAST(NULL AS DATETIME2(3)) AS [DueDateUtc], CAST(NULL AS NVARCHAR(250)) AS [BookTitle];
        RETURN;
    END

    DECLARE @OwnHoldId BIGINT = (
        SELECT TOP (1) [ReservationId]
        FROM [lib].[BookReservations] WITH (UPDLOCK, HOLDLOCK)
        WHERE [BookId] = @BookId AND [MemberId] = @MemberId AND [Status] IN (N'ReadyForPickup', N'Pending')
        ORDER BY [ReservedAtUtc] ASC
    );

    IF @CopyStatus = N'Reserved' AND @OwnHoldId IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT -5 AS [ResultCode], N'This copy is currently held on reservation for another member.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [LoanId], CAST(NULL AS DATETIME2(3)) AS [DueDateUtc], @BookTitle AS [BookTitle];
        RETURN;
    END

    IF @CopyStatus NOT IN (N'Available', N'Reserved')
    BEGIN
        ROLLBACK TRAN;
        SELECT -2 AS [ResultCode], N'Book copy is not available for issue (' + @CopyStatus + N').' AS [ResultMessage], CAST(NULL AS BIGINT) AS [LoanId], CAST(NULL AS DATETIME2(3)) AS [DueDateUtc], @BookTitle AS [BookTitle];
        RETURN;
    END

    SELECT TOP (1)
        @MaxBooks = p.[MaxBooksAllowed],
        @LoanDays = p.[LoanDays]
    FROM [lib].[BorrowingPolicies] AS p
    WHERE p.[MemberType] = @MemberType AND p.[IsActive] = 1;

    IF @MaxBooks <= 0
    BEGIN
        ROLLBACK TRAN;
        SELECT -4 AS [ResultCode], N'Active borrowing policy not configured for member type.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [LoanId], CAST(NULL AS DATETIME2(3)) AS [DueDateUtc], @BookTitle AS [BookTitle];
        RETURN;
    END

    SELECT @ActiveCount = COUNT(*)
    FROM [lib].[BookLoans]
    WHERE [MemberId] = @MemberId AND [LoanStatus] = N'Active';

    IF @ActiveCount >= @MaxBooks
    BEGIN
        ROLLBACK TRAN;
        SELECT -4 AS [ResultCode], N'Member has reached maximum borrowing limit.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [LoanId], CAST(NULL AS DATETIME2(3)) AS [DueDateUtc], @BookTitle AS [BookTitle];
        RETURN;
    END

    DECLARE @DueDateUtc DATETIME2(3) = DATEADD(DAY, @LoanDays, @NowUtc);

    INSERT INTO [lib].[BookLoans]
    (
        [CopyId], [BookId], [MemberId], [IssuedAtUtc], [DueDateUtc],
        [RenewalCount], [LoanStatus], [IssuedByUserId], [Remarks], [UpdatedAtUtc]
    )
    VALUES
    (
        @ResolvedCopyId, @BookId, @MemberId, @NowUtc, @DueDateUtc,
        0, N'Active', @IssuedByUserId, @Remarks, SYSUTCDATETIME()
    );

    DECLARE @LoanId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    UPDATE [lib].[BookCopies]
    SET [CopyStatus] = N'Issued', [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [CopyId] = @ResolvedCopyId;

    IF @OwnHoldId IS NOT NULL
    BEGIN
        UPDATE [lib].[BookReservations]
        SET [Status] = N'Fulfilled', [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [ReservationId] = @OwnHoldId;
    END

    COMMIT TRAN;

    SELECT
        0 AS [ResultCode],
        N'Book issued successfully.' AS [ResultMessage],
        @LoanId AS [LoanId],
        @DueDateUtc AS [DueDateUtc],
        @BookTitle AS [BookTitle];
END;
GO
