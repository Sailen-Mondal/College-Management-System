-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Indian SIS student master records aligned with Attendance, Library, and Hostel seeds (FR-STU-01..06).

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @BtechCseId BIGINT = (SELECT [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');
DECLARE @SecAId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'A');
DECLARE @SecBId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'B');

IF @ActiveYearId IS NOT NULL AND @BtechCseId IS NOT NULL AND @SecAId IS NOT NULL AND @SecBId IS NOT NULL
BEGIN
    SET IDENTITY_INSERT [sis].[Students] ON;

    MERGE INTO [sis].[Students] AS target
    USING (VALUES
        (CAST(1001 AS BIGINT), N'VITM26CSE001', N'26CSE001', N'100120260001', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Rahul Sharma',    CAST('2007-04-12' AS DATE), N'Male',   N'General', N'rahul.sharma@vitmkolkata.edu.in',    N'+919830021001', N'Rajesh Sharma',    N'+919830022001', N'XXXX-XXXX-1001', N'Salt Lake Sector II', N'Kolkata', N'West Bengal', N'Active'),
        (CAST(1002 AS BIGINT), N'VITM26CSE002', N'26CSE002', N'100120260002', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Priya Banerjee',  CAST('2007-07-19' AS DATE), N'Female', N'General', N'priya.banerjee@vitmkolkata.edu.in',  N'+919830021002', N'Subhajit Banerjee',N'+919830022002', N'XXXX-XXXX-1002', N'Ballygunge Place',    N'Kolkata', N'West Bengal', N'Active'),
        (CAST(1003 AS BIGINT), N'VITM26CSE003', N'26CSE003', N'100120260003', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Amitava Roy',     CAST('2007-01-25' AS DATE), N'Male',   N'OBC-NCL', N'amitava.roy@vitmkolkata.edu.in',     N'+919830021003', N'Tapas Roy',        N'+919830022003', N'XXXX-XXXX-1003', N'New Town AA-1',       N'Kolkata', N'West Bengal', N'Active'),
        (CAST(1004 AS BIGINT), N'VITM26CSE004', N'26CSE004', N'100120260004', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Sneha Mukherjee', CAST('2007-09-03' AS DATE), N'Female', N'General', N'sneha.mukherjee@vitmkolkata.edu.in', N'+919830021004', N'Anup Mukherjee',   N'+919830022004', N'XXXX-XXXX-1004', N'Jadavpur 8B',         N'Kolkata', N'West Bengal', N'Active'),
        (CAST(1005 AS BIGINT), N'VITM26CSE005', N'26CSE005', N'100120260005', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Anirban Ghosh',   CAST('2007-02-14' AS DATE), N'Male',   N'SC',      N'anirban.ghosh@vitmkolkata.edu.in',   N'+919830021005', N'Dipak Ghosh',      N'+919830022005', N'XXXX-XXXX-1005', N'Behala Chowrasta',    N'Kolkata', N'West Bengal', N'Active'),
        (CAST(1006 AS BIGINT), N'VITM26CSE006', N'26CSE006', N'100120260006', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Riya Chatterjee',  CAST('2007-05-22' AS DATE), N'Female', N'EWS',     N'riya.chatterjee@vitmkolkata.edu.in',  N'+919830021006', N'Suman Chatterjee',  N'+919830022006', N'XXXX-XXXX-1006', N'Indiranagar',         N'Bangalore',    N'Karnataka',     N'Active'),
        (CAST(1007 AS BIGINT), N'VITM26CSE007', N'26CSE007', N'100120260007', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Sayan Dasgupta',   CAST('2007-11-30' AS DATE), N'Male',   N'General', N'sayan.dasgupta@vitmkolkata.edu.in',   N'+919830021007', N'Arjun Dasgupta',    N'+919830022007', N'XXXX-XXXX-1007', N'Saket Block J',       N'Delhi',        N'Delhi',         N'Active'),
        (CAST(1008 AS BIGINT), N'VITM26CSE008', N'26CSE008', N'100120260008', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Aarav Kulkarni',   CAST('2007-03-18' AS DATE), N'Male',   N'General', N'aarav.kulkarni@vitmkolkata.edu.in',   N'+919830021008', N'Madhav Kulkarni',   N'+919830022008', N'XXXX-XXXX-1008', N'Kothrud Lane 4',      N'Pune',         N'Maharashtra',   N'Active'),
        (CAST(1009 AS BIGINT), N'VITM26CSE009', N'26CSE009', N'100120260009', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Ananya Sengupta',  CAST('2007-08-09' AS DATE), N'Female', N'General', N'ananya.sengupta@vitmkolkata.edu.in',  N'+919830021009', N'Subrata Sengupta',  N'+919830022009', N'XXXX-XXXX-1009', N'Lake Gardens',        N'Kolkata',      N'West Bengal',   N'Active'),
        (CAST(1010 AS BIGINT), N'VITM26CSE010', N'26CSE010', N'100120260010', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Rohan Deshmukh',   CAST('2007-06-21' AS DATE), N'Male',   N'OBC-NCL', N'rohan.deshmukh@vitmkolkata.edu.in',   N'+919830021010', N'Nitin Deshmukh',    N'+919830022010', N'XXXX-XXXX-1010', N'Powai Vihar',         N'Mumbai',       N'Maharashtra',   N'Active'),
        (CAST(1011 AS BIGINT), N'VITM26CSE011', N'26CSE011', N'100120260011', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Ishita Bose',      CAST('2007-10-14' AS DATE), N'Female', N'General', N'ishita.bose@vitmkolkata.edu.in',      N'+919830021011', N'Pinaki Bose',       N'+919830022011', N'XXXX-XXXX-1011', N'Park Circus',         N'Kolkata',      N'West Bengal',   N'Active'),
        (CAST(1012 AS BIGINT), N'VITM26CSE012', N'26CSE012', N'100120260012', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Siddharth Iyer',   CAST('2007-12-02' AS DATE), N'Male',   N'EWS',     N'siddharth.iyer@vitmkolkata.edu.in',   N'+919830021012', N'Venkatesh Iyer',    N'+919830022012', N'XXXX-XXXX-1012', N'Adyar Main Rd',       N'Chennai',      N'Tamil Nadu',    N'Active'),
        (CAST(1013 AS BIGINT), N'VITM26CSE013', N'26CSE013', N'100120260013', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Meera Krishnan',   CAST('2007-04-27' AS DATE), N'Female', N'General', N'meera.krishnan@vitmkolkata.edu.in',   N'+919830021013', N'Ramesh Krishnan',   N'+919830022013', N'XXXX-XXXX-1013', N'Jubilee Hills',       N'Hyderabad',    N'Telangana',     N'Active'),
        (CAST(1014 AS BIGINT), N'VITM26CSE014', N'26CSE014', N'100120260014', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Devansh Tiwari',   CAST('2007-09-15' AS DATE), N'Male',   N'General', N'devansh.tiwari@vitmkolkata.edu.in',   N'+919830021014', N'Alok Tiwari',       N'+919830022014', N'XXXX-XXXX-1014', N'Gomti Nagar',         N'Lucknow',      N'Uttar Pradesh', N'Active'),
        (CAST(1015 AS BIGINT), N'VITM26CSE015', N'26CSE015', N'100120260015', @ActiveYearId, @BtechCseId, @SecAId, 1, N'Tanya Agarwal',    CAST('2007-01-11' AS DATE), N'Female', N'General', N'tanya.agarwal@vitmkolkata.edu.in',    N'+919830021015', N'Sanjay Agarwal',    N'+919830022015', N'XXXX-XXXX-1015', N'Malviya Nagar',       N'Jaipur',       N'Rajasthan',     N'Active'),
        (CAST(1016 AS BIGINT), N'VITM26CSE016', N'26CSE016', N'100120260016', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Kunal Verma',      CAST('2007-07-05' AS DATE), N'Male',   N'OBC-NCL', N'kunal.verma@vitmkolkata.edu.in',      N'+919830021016', N'Deepak Verma',      N'+919830022016', N'XXXX-XXXX-1016', N'Boring Road',         N'Patna',        N'Bihar',         N'Active'),
        (CAST(1017 AS BIGINT), N'VITM26CSE017', N'26CSE017', N'100120260017', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Aditi Mohanty',    CAST('2007-05-09' AS DATE), N'Female', N'General', N'aditi.mohanty@vitmkolkata.edu.in',    N'+919830021017', N'Bikram Mohanty',    N'+919830022017', N'XXXX-XXXX-1017', N'Saheed Nagar',        N'Bhubaneswar',  N'Odisha',        N'Active'),
        (CAST(1018 AS BIGINT), N'VITM26CSE018', N'26CSE018', N'100120260018', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Pranav Soren',     CAST('2007-03-29' AS DATE), N'Male',   N'ST',      N'pranav.soren@vitmkolkata.edu.in',     N'+919830021018', N'Babulal Soren',     N'+919830022018', N'XXXX-XXXX-1018', N'Lalpur Chowk',        N'Ranchi',       N'Jharkhand',     N'Active'),
        (CAST(1019 AS BIGINT), N'VITM26CSE019', N'26CSE019', N'100120260019', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Nandini Dutta',    CAST('2007-08-23' AS DATE), N'Female', N'General', N'nandini.dutta@vitmkolkata.edu.in',    N'+919830021019', N'Partha Dutta',      N'+919830022019', N'XXXX-XXXX-1019', N'Shibpur Rd',          N'Howrah',       N'West Bengal',   N'Active'),
        (CAST(1020 AS BIGINT), N'VITM26CSE020', N'26CSE020', N'100120260020', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Vikramaditya Pal', CAST('2007-11-04' AS DATE), N'Male',   N'SC',      N'vikram.pal@vitmkolkata.edu.in',       N'+919830021020', N'Samar Pal',         N'+919830022020', N'XXXX-XXXX-1020', N'City Centre',         N'Durgapur',     N'West Bengal',   N'Active'),
        (CAST(1021 AS BIGINT), N'VITM26CSE021', N'26CSE021', N'100120260021', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Swati Chakraborty',CAST('2007-02-17' AS DATE), N'Female', N'General', N'swati.c@vitmkolkata.edu.in',          N'+919830021021', N'Tapan Chakraborty', N'+919830022021', N'XXXX-XXXX-1021', N'Hill Cart Rd',        N'Siliguri',     N'West Bengal',   N'Active'),
        (CAST(1022 AS BIGINT), N'VITM26CSE022', N'26CSE022', N'100120260022', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Harshvardhan Rao', CAST('2007-06-30' AS DATE), N'Male',   N'EWS',     N'harsh.rao@vitmkolkata.edu.in',        N'+919830021022', N'Prasad Rao',        N'+919830022022', N'XXXX-XXXX-1022', N'MVP Colony',          N'Visakhapatnam',N'Andhra Pradesh',N'Active'),
        (CAST(1023 AS BIGINT), N'VITM26CSE023', N'26CSE023', N'100120260023', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Pooja Patel',      CAST('2007-10-08' AS DATE), N'Female', N'OBC-NCL', N'pooja.patel@vitmkolkata.edu.in',      N'+919830021023', N'Kiran Patel',       N'+919830022023', N'XXXX-XXXX-1023', N'Navrangpura',         N'Ahmedabad',    N'Gujarat',       N'Active'),
        (CAST(1024 AS BIGINT), N'VITM26CSE024', N'26CSE024', N'100120260024', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Abhishek Naskar',  CAST('2007-04-03' AS DATE), N'Male',   N'SC',      N'abhishek.naskar@vitmkolkata.edu.in',  N'+919830021024', N'Goutam Naskar',     N'+919830022024', N'XXXX-XXXX-1024', N'Garia Station Rd',    N'Kolkata',      N'West Bengal',   N'Active'),
        (CAST(1025 AS BIGINT), N'VITM26CSE025', N'26CSE025', N'100120260025', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Shruti Menon',     CAST('2007-12-19' AS DATE), N'Female', N'General', N'shruti.menon@vitmkolkata.edu.in',     N'+919830021025', N'Rajeev Menon',      N'+919830022025', N'XXXX-XXXX-1025', N'Edappally',           N'Kochi',        N'Kerala',        N'Active')
    ) AS src ([StudentId], [EnrolmentNo], [RollNo], [ApaarAbcId], [AcademicYearId], [ProgramId], [SectionId], [CurrentSemester], [FullName], [DateOfBirth], [Gender], [AdmissionCategory], [Email], [Mobile], [GuardianName], [GuardianMobile], [MaskedAadhaar], [AddressLine], [City], [State], [Status])
    ON target.[StudentId] = src.[StudentId]
    WHEN NOT MATCHED THEN
        INSERT ([StudentId], [EnrolmentNo], [RollNo], [ApaarAbcId], [AcademicYearId], [ProgramId], [SectionId], [CurrentSemester], [FullName], [DateOfBirth], [Gender], [AdmissionCategory], [Email], [Mobile], [GuardianName], [GuardianMobile], [MaskedAadhaar], [AddressLine], [City], [State], [Status])
        VALUES (src.[StudentId], src.[EnrolmentNo], src.[RollNo], src.[ApaarAbcId], src.[AcademicYearId], src.[ProgramId], src.[SectionId], src.[CurrentSemester], src.[FullName], src.[DateOfBirth], src.[Gender], src.[AdmissionCategory], src.[Email], src.[Mobile], src.[GuardianName], src.[GuardianMobile], src.[MaskedAadhaar], src.[AddressLine], src.[City], src.[State], src.[Status]);

    SET IDENTITY_INSERT [sis].[Students] OFF;

    UPDATE [auth].[Users]
    SET [StudentId] = 1004,
        [FullName]  = N'Sneha Mukherjee',
        [Email]     = N'sneha.mukherjee@vitmkolkata.edu.in'
    WHERE [Username] = N'student.sneha'
      AND ([StudentId] IS NULL OR [StudentId] <> 1004 OR [FullName] <> N'Sneha Mukherjee');

    DECLARE @ParentUserId BIGINT = (SELECT TOP (1) [UserId] FROM [auth].[Users] WHERE [Username] = N'parent.sharma' OR [Username] LIKE N'%parent%');
    IF @ParentUserId IS NOT NULL
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM [sis].[ParentStudentMap] WHERE [ParentUserId] = @ParentUserId AND [StudentId] = 1001)
        BEGIN
            INSERT INTO [sis].[ParentStudentMap] ([ParentUserId], [StudentId], [Relationship], [IsPrimary])
            VALUES (@ParentUserId, 1001, N'Father', 1);
        END
        IF NOT EXISTS (SELECT 1 FROM [sis].[ParentStudentMap] WHERE [ParentUserId] = @ParentUserId AND [StudentId] = 1004)
        BEGIN
            INSERT INTO [sis].[ParentStudentMap] ([ParentUserId], [StudentId], [Relationship], [IsPrimary])
            VALUES (@ParentUserId, 1004, N'Guardian', 0);
        END
    END

    IF NOT EXISTS (SELECT 1 FROM [sis].[CertificateRequests] WHERE [CertificateNo] = N'CERT-BON-001001-SEED')
    BEGIN
        INSERT INTO [sis].[CertificateRequests] ([StudentId], [CertificateType], [CertificateNo], [Purpose], [Status])
        VALUES (1001, N'Bonafide', N'CERT-BON-001001-SEED', N'Education Loan Verification', N'Issued');
    END
END

PRINT N'[04_SIS_Seed] Idempotent Indian SIS student baseline applied.';
GO
