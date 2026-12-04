-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Indian Admission Cycles and sample applications across categories (FR-ADM-01..08).

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @BtechCseId BIGINT = (SELECT [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');

IF @ActiveYearId IS NOT NULL AND @BtechCseId IS NOT NULL
BEGIN
    MERGE INTO [adm].[AdmissionCycles] AS target
    USING (VALUES
        (@ActiveYearId, @BtechCseId, N'ADM-2026-CSE', N'B.Tech CSE Fall 2026 Intake', CAST('2026-04-01' AS DATE), CAST('2026-07-31' AS DATE), CAST(500.00 AS DECIMAL(10, 2)), 60, 30, 16, 9, 5, 0)
    ) AS src ([AcademicYearId], [ProgramId], [CycleCode], [Title], [OpenDate], [CloseDate], [ApplicationFeeInr], [TotalIntake], [GeneralSeats], [ObcNclSeats], [ScSeats], [StSeats], [EwsSeats])
    ON target.[CycleCode] = src.[CycleCode]
    WHEN NOT MATCHED THEN
        INSERT ([AcademicYearId], [ProgramId], [CycleCode], [Title], [OpenDate], [CloseDate], [ApplicationFeeInr], [TotalIntake], [GeneralSeats], [ObcNclSeats], [ScSeats], [StSeats], [EwsSeats], [IsActive])
        VALUES (src.[AcademicYearId], src.[ProgramId], src.[CycleCode], src.[Title], src.[OpenDate], src.[CloseDate], src.[ApplicationFeeInr], src.[TotalIntake], src.[GeneralSeats], src.[ObcNclSeats], src.[ScSeats], src.[StSeats], src.[EwsSeats], 1);

    DECLARE @CycleId BIGINT = (SELECT [CycleId] FROM [adm].[AdmissionCycles] WHERE [CycleCode] = N'ADM-2026-CSE');

    IF @CycleId IS NOT NULL
    BEGIN
        MERGE INTO [adm].[Applications] AS target
        USING (VALUES
            (N'ADM26-001-0001', @CycleId, @BtechCseId, @ActiveYearId, N'Arjun Verma',     CAST('2008-03-10' AS DATE), N'Male',   N'General', 0, N'arjun.verma@example.in',   N'+919830091001', N'Vikram Verma',  N'+919830092001', N'Kolkata',   N'West Bengal', CAST(94.20 AS DECIMAL(5, 2)), CAST(185.00 AS DECIMAL(6, 2)), CAST(148.68 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1001', N'Verified'),
            (N'ADM26-001-0002', @CycleId, @BtechCseId, @ActiveYearId, N'Neha Kulkarni',   CAST('2008-06-18' AS DATE), N'Female', N'OBC-NCL', 0, N'neha.k@example.in',        N'+919830091002', N'Prakash K.',    N'+919830092002', N'Pune',      N'Maharashtra', CAST(91.50 AS DECIMAL(5, 2)), CAST(178.00 AS DECIMAL(6, 2)), CAST(143.40 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1002', N'Verified'),
            (N'ADM26-001-0003', @CycleId, @BtechCseId, @ActiveYearId, N'Soumya Mondal',   CAST('2008-08-22' AS DATE), N'Male',   N'SC',      0, N'soumya.m@example.in',      N'+919830091003', N'Haripada M.',   N'+919830092003', N'Howrah',    N'West Bengal', CAST(88.00 AS DECIMAL(5, 2)), CAST(160.00 AS DECIMAL(6, 2)), CAST(131.20 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1003', N'Submitted'),
            (N'ADM26-001-0004', @CycleId, @BtechCseId, @ActiveYearId, N'Kavya Nair',      CAST('2008-01-12' AS DATE), N'Female', N'EWS',     0, N'kavya.nair@example.in',    N'+919830091004', N'Suresh Nair',   N'+919830092004', N'Bengaluru', N'Karnataka',   CAST(90.00 AS DECIMAL(5, 2)), CAST(170.00 AS DECIMAL(6, 2)), CAST(138.00 AS DECIMAL(7, 2)), N'Pending', NULL,             N'Submitted')
        ) AS src ([ApplicationNo], [CycleId], [ProgramId], [AcademicYearId], [FullName], [DateOfBirth], [Gender], [Category], [IsPwD], [Email], [Mobile], [GuardianName], [GuardianMobile], [City], [State], [TwelfthPercent], [EntranceScore], [MeritIndexScore], [PaymentStatus], [PaymentReference], [ScrutinyStatus])
        ON target.[ApplicationNo] = src.[ApplicationNo]
        WHEN NOT MATCHED THEN
            INSERT ([ApplicationNo], [CycleId], [ProgramId], [AcademicYearId], [FullName], [DateOfBirth], [Gender], [Category], [IsPwD], [Email], [Mobile], [GuardianName], [GuardianMobile], [City], [State], [TwelfthPercent], [EntranceScore], [MeritIndexScore], [PaymentStatus], [PaymentReference], [ScrutinyStatus])
            VALUES (src.[ApplicationNo], src.[CycleId], src.[ProgramId], src.[AcademicYearId], src.[FullName], src.[DateOfBirth], src.[Gender], src.[Category], src.[IsPwD], src.[Email], src.[Mobile], src.[GuardianName], src.[GuardianMobile], src.[City], src.[State], src.[TwelfthPercent], src.[EntranceScore], src.[MeritIndexScore], src.[PaymentStatus], src.[PaymentReference], src.[ScrutinyStatus]);
    END
END

PRINT N'[03_Admissions_Seed] Idempotent Indian Admissions cycle & application baseline applied.';
GO
