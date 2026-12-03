-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists student fee demands/invoices with live net balance calculation (FR-FEE-02, FR-FEE-08).

CREATE PROCEDURE [fee].[usp_FEE_Demand_List]
    @AcademicYearId BIGINT       = NULL,
    @StudentId      BIGINT       = NULL,
    @DemandStatus   NVARCHAR(24) = NULL,
    @OverdueOnly    BIT          = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = CAST(SYSUTCDATETIME() AS DATE);

    SELECT
        [DemandId],
        [DemandNo],
        [AcademicYearId],
        [SemesterNumber],
        [StudentId],
        [EnrolmentNo],
        [StudentName],
        [FeeCategory],
        [FeeHeadCode],
        [SourceModule],
        [SourceRecordId],
        [Description],
        [AmountInr],
        [ConcessionAmountInr],
        [PaidAmountInr],
        ([AmountInr] - [ConcessionAmountInr] - [PaidAmountInr]) AS [BalanceInr],
        [DueDate],
        [DemandStatus],
        [CreatedAtUtc]
    FROM [fee].[StudentFeeDemands]
    WHERE (@AcademicYearId IS NULL OR [AcademicYearId] = @AcademicYearId)
      AND (@StudentId IS NULL OR [StudentId] = @StudentId)
      AND (@DemandStatus IS NULL OR [DemandStatus] = @DemandStatus)
      AND (@OverdueOnly = 0 OR ([DemandStatus] IN (N'Pending', N'Partial') AND [DueDate] < @Today))
    ORDER BY
        CASE WHEN [DemandStatus] IN (N'Pending', N'Partial') THEN 0 ELSE 1 END ASC,
        [DueDate] ASC,
        [DemandId] DESC;
END;
GO
