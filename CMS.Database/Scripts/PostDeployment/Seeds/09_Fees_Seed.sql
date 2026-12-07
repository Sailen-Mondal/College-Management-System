-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Indian Fee Structures, Term Demands, and sample cleared receipts (FR-FEE-01..08).

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @BtechCseId BIGINT = (SELECT [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');

IF @ActiveYearId IS NOT NULL AND @BtechCseId IS NOT NULL
BEGIN
    MERGE INTO [fee].[FeeStructures] AS target
    USING (VALUES
        (@ActiveYearId, @BtechCseId, 1, N'Tuition', N'TUIT-SEM1', N'B.Tech Semester 1 Tuition Fee', CAST(45000.00 AS DECIMAL(12, 2)), 2, CAST('2026-08-31' AS DATE), CAST(25.00 AS DECIMAL(8, 2))),
        (@ActiveYearId, @BtechCseId, 1, N'Exam',    N'EXAM-SEM1', N'Semester 1 University Exam Fee', CAST(2500.00 AS DECIMAL(12, 2)),  1, CAST('2026-10-15' AS DATE), CAST(50.00 AS DECIMAL(8, 2)))
    ) AS src ([AcademicYearId], [ProgramId], [SemesterNumber], [FeeCategory], [FeeHeadCode], [FeeHeadName], [AmountInr], [InstallmentsAllowed], [DueDate], [LateFinePerDayInr])
    ON target.[AcademicYearId] = src.[AcademicYearId] AND target.[ProgramId] = src.[ProgramId] AND target.[SemesterNumber] = src.[SemesterNumber] AND target.[FeeHeadCode] = src.[FeeHeadCode]
    WHEN NOT MATCHED THEN
        INSERT ([AcademicYearId], [ProgramId], [SemesterNumber], [FeeCategory], [FeeHeadCode], [FeeHeadName], [AmountInr], [InstallmentsAllowed], [DueDate], [LateFinePerDayInr], [IsActive])
        VALUES (src.[AcademicYearId], src.[ProgramId], src.[SemesterNumber], src.[FeeCategory], src.[FeeHeadCode], src.[FeeHeadName], src.[AmountInr], src.[InstallmentsAllowed], src.[DueDate], src.[LateFinePerDayInr], 1);

    EXEC [fee].[usp_FEE_Demand_GenerateForTerm] @AcademicYearId = @ActiveYearId, @ProgramId = @BtechCseId, @SemesterNumber = 1;

    -- Mark Rahul (1001), Priya (1002), and extra top students Paid so receipts and MIS totals reflect realistic campus collection.
    UPDATE [fee].[StudentFeeDemands]
    SET [PaidAmountInr] = [AmountInr], [DemandStatus] = N'Paid', [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [StudentId] IN (1001, 1002, 1006, 1008, 1009, 1011, 1013, 1015) AND [DemandStatus] <> N'Paid';

    IF NOT EXISTS (SELECT 1 FROM [fee].[FeePayments] WHERE [ReceiptNo] = N'REC-FY26-SEED-1001')
    BEGIN
        DECLARE @RahulDemandId BIGINT = (SELECT TOP (1) [DemandId] FROM [fee].[StudentFeeDemands] WHERE [StudentId] = 1001 AND [FeeHeadCode] = N'TUIT-SEM1');
        IF @RahulDemandId IS NOT NULL
        BEGIN
            INSERT INTO [fee].[FeePayments] ([ReceiptNo], [DemandId], [StudentId], [AmountInr], [PaymentMode], [GatewayPaymentId], [ClearanceStatus], [Remarks])
            VALUES (N'REC-FY26-SEED-1001', @RahulDemandId, 1001, 45000.00, N'Online', N'RZP-SEED-1001', N'Cleared', N'Seeded Semester 1 tuition payment');
        END
    END

    IF NOT EXISTS (SELECT 1 FROM [fee].[FeePayments] WHERE [ReceiptNo] = N'REC-FY26-SEED-1002')
    BEGIN
        INSERT INTO [fee].[FeePayments] ([ReceiptNo], [DemandId], [StudentId], [AmountInr], [PaymentMode], [GatewayPaymentId], [ClearanceStatus], [Remarks])
        SELECT N'REC-FY26-SEED-' + CAST([StudentId] AS NVARCHAR(10)), [DemandId], [StudentId], [AmountInr], N'Online', N'RZP-SEED-' + CAST([StudentId] AS NVARCHAR(10)), N'Cleared', N'Seeded Semester 1 tuition clearance'
        FROM [fee].[StudentFeeDemands]
        WHERE [StudentId] IN (1002, 1006, 1008, 1009, 1011, 1013, 1015) AND [FeeHeadCode] = N'TUIT-SEM1';
    END
END

PRINT N'[09_Fees_Seed] Idempotent Indian Fees baseline applied.';
GO
