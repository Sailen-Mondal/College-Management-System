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
            (N'ADM26-001-0003', @CycleId, @BtechCseId, @ActiveYearId, N'Soumya Mondal',   CAST('2008-08-22' AS DATE), N'Male',   N'SC',      0, N'soumya.m@example.in',      N'+919830091003', N'Haripada M.',   N'+919830092003', N'Howrah',        N'West Bengal',    CAST(88.00 AS DECIMAL(5, 2)), CAST(160.00 AS DECIMAL(6, 2)), CAST(131.20 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1003', N'Submitted'),
            (N'ADM26-001-0004', @CycleId, @BtechCseId, @ActiveYearId, N'Kavya Nair',      CAST('2008-01-12' AS DATE), N'Female', N'EWS',     0, N'kavya.nair@example.in',    N'+919830091004', N'Suresh Nair',   N'+919830092004', N'Bengaluru',     N'Karnataka',      CAST(90.00 AS DECIMAL(5, 2)), CAST(170.00 AS DECIMAL(6, 2)), CAST(138.00 AS DECIMAL(7, 2)), N'Pending', NULL,             N'Submitted'),
            (N'ADM26-001-0005', @CycleId, @BtechCseId, @ActiveYearId, N'Ritam Ganguly',   CAST('2008-04-05' AS DATE), N'Male',   N'General', 0, N'ritam.g@example.in',       N'+919830091005', N'Dipankar G.',   N'+919830092005', N'Kolkata',       N'West Bengal',    CAST(96.40 AS DECIMAL(5, 2)), CAST(191.00 AS DECIMAL(6, 2)), CAST(153.44 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1005', N'Verified'),
            (N'ADM26-001-0006', @CycleId, @BtechCseId, @ActiveYearId, N'Diya Chatterjee', CAST('2008-07-19' AS DATE), N'Female', N'General', 0, N'diya.c@example.in',        N'+919830091006', N'Aniruddha C.',  N'+919830092006', N'Durgapur',      N'West Bengal',    CAST(93.10 AS DECIMAL(5, 2)), CAST(182.00 AS DECIMAL(6, 2)), CAST(146.36 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1006', N'Verified'),
            (N'ADM26-001-0007', @CycleId, @BtechCseId, @ActiveYearId, N'Manish Yadav',    CAST('2008-02-28' AS DATE), N'Male',   N'OBC-NCL', 0, N'manish.y@example.in',      N'+919830091007', N'Rajesh Yadav',  N'+919830092007', N'Patna',         N'Bihar',          CAST(89.50 AS DECIMAL(5, 2)), CAST(168.00 AS DECIMAL(6, 2)), CAST(136.60 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1007', N'Verified'),
            (N'ADM26-001-0008', @CycleId, @BtechCseId, @ActiveYearId, N'Snehal Joshi',    CAST('2008-09-11' AS DATE), N'Female', N'General', 0, N'snehal.j@example.in',      N'+919830091008', N'Milind Joshi',  N'+919830092008', N'Pune',          N'Maharashtra',    CAST(92.80 AS DECIMAL(5, 2)), CAST(180.00 AS DECIMAL(6, 2)), CAST(145.12 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1008', N'Shortlisted'),
            (N'ADM26-001-0009', @CycleId, @BtechCseId, @ActiveYearId, N'Tushar Paul',     CAST('2008-05-15' AS DATE), N'Male',   N'OBC-NCL', 0, N'tushar.p@example.in',      N'+919830091009', N'Gautam Paul',   N'+919830092009', N'Siliguri',      N'West Bengal',    CAST(86.20 AS DECIMAL(5, 2)), CAST(155.00 AS DECIMAL(6, 2)), CAST(127.48 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1009', N'Submitted'),
            (N'ADM26-001-0010', @CycleId, @BtechCseId, @ActiveYearId, N'Anjali Sharma',   CAST('2008-11-03' AS DATE), N'Female', N'EWS',     0, N'anjali.s@example.in',      N'+919830091010', N'Vinod Sharma',  N'+919830092010', N'Delhi',         N'Delhi',          CAST(91.00 AS DECIMAL(5, 2)), CAST(174.00 AS DECIMAL(6, 2)), CAST(140.80 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1010', N'Verified'),
            (N'ADM26-001-0011', @CycleId, @BtechCseId, @ActiveYearId, N'Rakesh Hansda',   CAST('2008-12-20' AS DATE), N'Male',   N'ST',      0, N'rakesh.h@example.in',      N'+919830091011', N'Suresh Hansda', N'+919830092011', N'Ranchi',        N'Jharkhand',      CAST(84.00 AS DECIMAL(5, 2)), CAST(148.00 AS DECIMAL(6, 2)), CAST(122.40 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1011', N'Verified'),
            (N'ADM26-001-0012', @CycleId, @BtechCseId, @ActiveYearId, N'Bhavna Reddy',    CAST('2008-10-08' AS DATE), N'Female', N'General', 0, N'bhavna.r@example.in',      N'+919830091012', N'Srinivas R.',   N'+919830092012', N'Hyderabad',     N'Telangana',      CAST(95.10 AS DECIMAL(5, 2)), CAST(188.00 AS DECIMAL(6, 2)), CAST(150.84 AS DECIMAL(7, 2)), N'Paid',    N'RZP-TEST-1012', N'Admitted'),
            (N'ADM26-001-0013', @CycleId, @BtechCseId, @ActiveYearId, N'Saurabh Halder',  CAST('2008-06-02' AS DATE), N'Male',   N'SC',      0, N'saurabh.h@example.in',     N'+919830091013', N'Nitai Halder',  N'+919830092013', N'Kalyani',       N'West Bengal',    CAST(87.40 AS DECIMAL(5, 2)), CAST(158.00 AS DECIMAL(6, 2)), CAST(129.76 AS DECIMAL(7, 2)), N'Pending', NULL,             N'Submitted'),
            (N'ADM26-001-0014', @CycleId, @BtechCseId, @ActiveYearId, N'Nisha Kapoor',    CAST('2008-03-27' AS DATE), N'Female', N'General', 0, N'nisha.k@example.in',       N'+919830091014', N'Tarun Kapoor',  N'+919830092014', N'Jaipur',        N'Rajasthan',      CAST(79.00 AS DECIMAL(5, 2)), CAST(110.00 AS DECIMAL(6, 2)), CAST(97.60 AS DECIMAL(7, 2)),  N'Paid',    N'RZP-TEST-1014', N'Rejected')
        ) AS src ([ApplicationNo], [CycleId], [ProgramId], [AcademicYearId], [FullName], [DateOfBirth], [Gender], [Category], [IsPwD], [Email], [Mobile], [GuardianName], [GuardianMobile], [City], [State], [TwelfthPercent], [EntranceScore], [MeritIndexScore], [PaymentStatus], [PaymentReference], [ScrutinyStatus])
        ON target.[ApplicationNo] = src.[ApplicationNo]
        WHEN MATCHED AND target.[ApplicationNo] = N'ADM26-001-0012' AND target.[ScrutinyStatus] = N'Shortlisted' THEN
            UPDATE SET target.[ScrutinyStatus] = src.[ScrutinyStatus], target.[UpdatedAtUtc] = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN
            INSERT ([ApplicationNo], [CycleId], [ProgramId], [AcademicYearId], [FullName], [DateOfBirth], [Gender], [Category], [IsPwD], [Email], [Mobile], [GuardianName], [GuardianMobile], [City], [State], [TwelfthPercent], [EntranceScore], [MeritIndexScore], [PaymentStatus], [PaymentReference], [ScrutinyStatus])
            VALUES (src.[ApplicationNo], src.[CycleId], src.[ProgramId], src.[AcademicYearId], src.[FullName], src.[DateOfBirth], src.[Gender], src.[Category], src.[IsPwD], src.[Email], src.[Mobile], src.[GuardianName], src.[GuardianMobile], src.[City], src.[State], src.[TwelfthPercent], src.[EntranceScore], src.[MeritIndexScore], src.[PaymentStatus], src.[PaymentReference], src.[ScrutinyStatus]);
    END
END

PRINT N'[03_Admissions_Seed] Idempotent Indian Admissions cycle & application baseline applied.';
GO
