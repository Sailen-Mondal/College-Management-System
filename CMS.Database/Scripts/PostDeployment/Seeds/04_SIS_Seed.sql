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
        (CAST(1006 AS BIGINT), N'VITM26CSE006', N'26CSE006', N'100120260006', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Riya Chatterjee', CAST('2007-05-22' AS DATE), N'Female', N'EWS',     N'riya.chatterjee@vitmkolkata.edu.in', N'+919830021006', N'Suman Chatterjee', N'+919830022006', N'XXXX-XXXX-1006', N'Indiranagar',         N'Bangalore', N'Karnataka', N'Active'),
        (CAST(1007 AS BIGINT), N'VITM26CSE007', N'26CSE007', N'100120260007', @ActiveYearId, @BtechCseId, @SecBId, 1, N'Sayan Dasgupta',  CAST('2007-11-30' AS DATE), N'Male',   N'General', N'sayan.dasgupta@vitmkolkata.edu.in',  N'+919830021007', N'Arjun Dasgupta',   N'+919830022007', N'XXXX-XXXX-1007', N'Saket Block J',       N'Delhi',   N'Delhi',       N'Active')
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
       AND NOT EXISTS (SELECT 1 FROM [sis].[ParentStudentMap] WHERE [ParentUserId] = @ParentUserId AND [StudentId] = 1001)
    BEGIN
        INSERT INTO [sis].[ParentStudentMap] ([ParentUserId], [StudentId], [Relationship], [IsPrimary])
        VALUES (@ParentUserId, 1001, N'Father', 1);
    END

    IF NOT EXISTS (SELECT 1 FROM [sis].[CertificateRequests] WHERE [CertificateNo] = N'CERT-BON-001001-SEED')
    BEGIN
        INSERT INTO [sis].[CertificateRequests] ([StudentId], [CertificateType], [CertificateNo], [Purpose], [Status])
        VALUES (1001, N'Bonafide', N'CERT-BON-001001-SEED', N'Education Loan Verification', N'Issued');
    END
END

PRINT N'[04_SIS_Seed] Idempotent Indian SIS student baseline applied.';
GO
