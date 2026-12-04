-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Updates cheque clearance state to Cleared or Bounced (assessing INR 500 bounce penalty demand) (FR-FEE-05, FR-FEE-06).

CREATE PROCEDURE [fee].[usp_FEE_Payment_UpdateChequeStatus]
    @PaymentId        BIGINT,
    @ClearanceStatus  NVARCHAR(24),
    @BouncePenaltyInr DECIMAL(10, 2) = 500.00
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @DemandId BIGINT;
    DECLARE @StudentId BIGINT;
    DECLARE @AmountInr DECIMAL(12, 2);
    DECLARE @OldClearance NVARCHAR(24);
    DECLARE @AcademicYearId BIGINT;
    DECLARE @Semester INT;
    DECLARE @Enrol NVARCHAR(32);
    DECLARE @Name NVARCHAR(150);

    BEGIN TRAN;

    SELECT TOP (1)
        @DemandId       = p.[DemandId],
        @StudentId      = p.[StudentId],
        @AmountInr      = p.[AmountInr],
        @OldClearance   = p.[ClearanceStatus],
        @AcademicYearId = d.[AcademicYearId],
        @Semester       = d.[SemesterNumber],
        @Enrol          = d.[EnrolmentNo],
        @Name           = d.[StudentName]
    FROM [fee].[FeePayments] AS p WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN [fee].[StudentFeeDemands] AS d ON d.[DemandId] = p.[DemandId]
    WHERE p.[PaymentId] = @PaymentId;

    IF @DemandId IS NULL OR @OldClearance <> N'PendingClearance'
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    UPDATE [fee].[FeePayments]
    SET
        [ClearanceStatus]  = @ClearanceStatus,
        [BouncePenaltyInr] = CASE WHEN @ClearanceStatus = N'Bounced' THEN @BouncePenaltyInr ELSE 0.00 END
    WHERE [PaymentId] = @PaymentId;

    IF @ClearanceStatus = N'Cleared'
    BEGIN
        UPDATE [fee].[StudentFeeDemands]
        SET
            [PaidAmountInr] = [PaidAmountInr] + @AmountInr,
            [DemandStatus]  = CASE WHEN ([PaidAmountInr] + @AmountInr + [ConcessionAmountInr]) >= [AmountInr] THEN N'Paid' ELSE N'Partial' END,
            [UpdatedAtUtc]  = SYSUTCDATETIME()
        WHERE [DemandId] = @DemandId;
    END
    ELSE IF @ClearanceStatus = N'Bounced' AND @BouncePenaltyInr > 0
    BEGIN
        DECLARE @PenaltyNo NVARCHAR(40) = N'DEM-BNC-' + CAST(@PaymentId AS NVARCHAR(12));
        INSERT INTO [fee].[StudentFeeDemands]
        ([DemandNo], [AcademicYearId], [SemesterNumber], [StudentId], [EnrolmentNo], [StudentName], [FeeCategory], [FeeHeadCode], [SourceModule], [SourceRecordId], [Description], [AmountInr], [DueDate], [DemandStatus])
        VALUES
        (@PenaltyNo, @AcademicYearId, @Semester, @StudentId, @Enrol, @Name, N'Misc', N'CHQ-BOUNCE', N'LateFine', @PaymentId, N'Cheque Bounce Penalty Charge', @BouncePenaltyInr, CAST(SYSUTCDATETIME() AS DATE), N'Pending');
    END

    COMMIT TRAN;

    SELECT 1 AS [RowsAffected];
END;
GO
