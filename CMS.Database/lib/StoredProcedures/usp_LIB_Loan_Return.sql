-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Atomically returns or marks lost a loan, assesses overdue/lost INR fine, and promotes next OPAC reservation (FR-LIB-02..04).

CREATE PROCEDURE [lib].[usp_LIB_Loan_Return]
    @LoanId           BIGINT,
    @ReturnedByUserId BIGINT        = NULL,
    @IsLost           BIT           = 0,
    @ConditionStatus  NVARCHAR(32)  = NULL,
    @ReturnedAtUtc    DATETIME2(3)  = NULL,
    @Remarks          NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = ISNULL(@ReturnedAtUtc, SYSUTCDATETIME());
    DECLARE @CopyId BIGINT;
    DECLARE @BookId BIGINT;
    DECLARE @MemberId BIGINT;
    DECLARE @DueDateUtc DATETIME2(3);
    DECLARE @LoanStatus NVARCHAR(24);
    DECLARE @MemberType NVARCHAR(32);
    DECLARE @BookTitle NVARCHAR(250);
    DECLARE @ReplacementCost DECIMAL(10, 2);
    DECLARE @FinePerDay DECIMAL(8, 2) = 5.00;
    DECLARE @GraceDays INT = 0;

    BEGIN TRAN;

    SELECT TOP (1)
        @CopyId          = l.[CopyId],
        @BookId          = l.[BookId],
        @MemberId        = l.[MemberId],
        @DueDateUtc      = l.[DueDateUtc],
        @LoanStatus      = l.[LoanStatus],
        @MemberType      = m.[MemberType],
        @BookTitle       = b.[Title],
        @ReplacementCost = b.[ReplacementCostInr]
    FROM [lib].[BookLoans] AS l WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN [lib].[LibraryMembers] AS m ON m.[MemberId] = l.[MemberId]
    INNER JOIN [lib].[Books] AS b ON b.[BookId] = l.[BookId]
    WHERE l.[LoanId] = @LoanId;

    IF @CopyId IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Loan record was not found.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [FineId], CAST(0.00 AS DECIMAL(10, 2)) AS [FineAmountInr], CAST(NULL AS BIGINT) AS [PromotedReservationId], CAST(NULL AS NVARCHAR(256)) AS [PromotedEmail], CAST(NULL AS NVARCHAR(20)) AS [PromotedMobile], CAST(NULL AS NVARCHAR(250)) AS [BookTitle];
        RETURN;
    END

    IF @LoanStatus <> N'Active'
    BEGIN
        ROLLBACK TRAN;
        SELECT -2 AS [ResultCode], N'Loan is already closed (' + @LoanStatus + N').' AS [ResultMessage], CAST(NULL AS BIGINT) AS [FineId], CAST(0.00 AS DECIMAL(10, 2)) AS [FineAmountInr], CAST(NULL AS BIGINT) AS [PromotedReservationId], CAST(NULL AS NVARCHAR(256)) AS [PromotedEmail], CAST(NULL AS NVARCHAR(20)) AS [PromotedMobile], @BookTitle AS [BookTitle];
        RETURN;
    END

    SELECT TOP (1)
        @FinePerDay = [FinePerDayInr],
        @GraceDays  = [GraceDays]
    FROM [lib].[BorrowingPolicies]
    WHERE [MemberType] = @MemberType AND [IsActive] = 1;

    DECLARE @FineId BIGINT = NULL;
    DECLARE @FineAmount DECIMAL(10, 2) = 0.00;
    DECLARE @FineType NVARCHAR(24) = N'Overdue';

    IF @IsLost = 1
    BEGIN
        SET @FineType = N'LostBook';
        SET @FineAmount = ISNULL(@ReplacementCost, 500.00);
    END
    ELSE
    BEGIN
        DECLARE @DaysLate INT = DATEDIFF(DAY, CAST(@DueDateUtc AS DATE), CAST(@NowUtc AS DATE)) - ISNULL(@GraceDays, 0);
        IF @DaysLate > 0 AND @FinePerDay > 0
        BEGIN
            SET @FineAmount = CAST(@DaysLate AS DECIMAL(10, 2)) * @FinePerDay;
        END
    END

    UPDATE [lib].[BookLoans]
    SET
        [ReturnedAtUtc]    = @NowUtc,
        [LoanStatus]       = CASE WHEN @IsLost = 1 THEN N'Lost' ELSE N'Returned' END,
        [ReturnedByUserId] = @ReturnedByUserId,
        [Remarks]          = ISNULL(@Remarks, [Remarks]),
        [UpdatedAtUtc]     = SYSUTCDATETIME()
    WHERE [LoanId] = @LoanId;

    IF @FineAmount > 0
    BEGIN
        INSERT INTO [lib].[LibraryFines]
        (
            [LoanId], [MemberId], [FineType], [FineAmountInr], [FineStatus], [FeeSyncStatus]
        )
        VALUES
        (
            @LoanId, @MemberId, @FineType, @FineAmount, N'Pending', N'Pending'
        );
        SET @FineId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END

    DECLARE @PromotedResId BIGINT = NULL;
    DECLARE @PromotedEmail NVARCHAR(256) = NULL;
    DECLARE @PromotedMobile NVARCHAR(20) = NULL;

    IF @IsLost = 1
    BEGIN
        UPDATE [lib].[BookCopies]
        SET [CopyStatus] = N'Lost', [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [CopyId] = @CopyId;
    END
    ELSE
    BEGIN
        SELECT TOP (1)
            @PromotedResId  = r.[ReservationId],
            @PromotedEmail  = m.[Email],
            @PromotedMobile = m.[Mobile]
        FROM [lib].[BookReservations] AS r WITH (UPDLOCK, HOLDLOCK)
        INNER JOIN [lib].[LibraryMembers] AS m ON m.[MemberId] = r.[MemberId]
        WHERE r.[BookId] = @BookId AND r.[Status] = N'Pending'
        ORDER BY r.[ReservedAtUtc] ASC;

        IF @PromotedResId IS NOT NULL
        BEGIN
            UPDATE [lib].[BookReservations]
            SET
                [Status]       = N'ReadyForPickup',
                [ReadyAtUtc]   = @NowUtc,
                [ExpiresAtUtc] = DATEADD(HOUR, 48, @NowUtc),
                [UpdatedAtUtc] = SYSUTCDATETIME()
            WHERE [ReservationId] = @PromotedResId;

            UPDATE [lib].[BookCopies]
            SET
                [CopyStatus]      = N'Reserved',
                [ConditionStatus] = ISNULL(@ConditionStatus, [ConditionStatus]),
                [UpdatedAtUtc]    = SYSUTCDATETIME()
            WHERE [CopyId] = @CopyId;
        END
        ELSE
        BEGIN
            UPDATE [lib].[BookCopies]
            SET
                [CopyStatus]      = CASE WHEN @ConditionStatus = N'Damaged' THEN N'Damaged' ELSE N'Available' END,
                [ConditionStatus] = ISNULL(@ConditionStatus, [ConditionStatus]),
                [UpdatedAtUtc]    = SYSUTCDATETIME()
            WHERE [CopyId] = @CopyId;
        END
    END

    COMMIT TRAN;

    SELECT
        0 AS [ResultCode],
        CASE WHEN @IsLost = 1 THEN N'Loan marked lost and replacement fine assessed.' ELSE N'Book returned successfully.' END AS [ResultMessage],
        @FineId AS [FineId],
        @FineAmount AS [FineAmountInr],
        @PromotedResId AS [PromotedReservationId],
        @PromotedEmail AS [PromotedEmail],
        @PromotedMobile AS [PromotedMobile],
        @BookTitle AS [BookTitle];
END;
GO
