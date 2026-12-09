-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Idempotent MERGE seed data for Indian Faculty profiles, leave types, balances, allocations, and anonymous feedback (FR-FAC-01..06).

MERGE INTO [fac].[LeaveTypes] AS target
USING (VALUES
    (N'CL',  N'Casual Leave',                 12.0, CAST(1 AS BIT), CAST(0 AS BIT),  5, CAST(0 AS BIT)),
    (N'SL',  N'Sick Leave',                   10.0, CAST(1 AS BIT), CAST(1 AS BIT), 15, CAST(1 AS BIT)),
    (N'EL',  N'Earned Leave',                 15.0, CAST(1 AS BIT), CAST(1 AS BIT), 30, CAST(0 AS BIT)),
    (N'OD',  N'On Duty (Academic/Exam)',      10.0, CAST(1 AS BIT), CAST(0 AS BIT), 10, CAST(1 AS BIT)),
    (N'LWP', N'Leave Without Pay',           365.0, CAST(0 AS BIT), CAST(0 AS BIT), 90, CAST(0 AS BIT))
) AS src ([LeaveCode], [LeaveName], [DefaultAnnualQuota], [IsPaid], [AllowCarryForward], [MaxConsecutiveDays], [RequiresDocument])
ON target.[LeaveCode] = src.[LeaveCode]
WHEN NOT MATCHED THEN
    INSERT ([LeaveCode], [LeaveName], [DefaultAnnualQuota], [IsPaid], [AllowCarryForward], [MaxConsecutiveDays], [RequiresDocument], [IsActive])
    VALUES (src.[LeaveCode], src.[LeaveName], src.[DefaultAnnualQuota], src.[IsPaid], src.[AllowCarryForward], src.[MaxConsecutiveDays], src.[RequiresDocument], 1);

DECLARE @CseDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'CSE');
DECLARE @EceDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'ECE');
DECLARE @BbaDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'BBA');

IF @CseDeptId IS NOT NULL AND @EceDeptId IS NOT NULL AND @BbaDeptId IS NOT NULL
BEGIN
    MERGE INTO [fac].[FacultyProfiles] AS target
    USING (VALUES
        (@CseDeptId, N'FAC-CSE-001', N'Arindam',    N'Chatterjee', N'Dr. Arindam Chatterjee', N'arindam.chatterjee@vitmkolkata.edu.in', N'+91-98300-11201', N'Male',   CAST('1978-04-12' AS DATE), CAST('2012-07-02' AS DATE), N'Professor & HOD',    N'Permanent', N'Ph.D. (CSE), IIT Kharagpur',     N'Distributed Systems',   14.5, 14, CAST(1 AS BIT), N'Active', N'CSE-HOD-101'),
        (@CseDeptId, N'FAC-CSE-002', N'Debolina',   N'Sen',        N'Prof. Debolina Sen',     N'debolina.sen@vitmkolkata.edu.in',       N'+91-98300-11202', N'Female', CAST('1985-09-21' AS DATE), CAST('2016-01-15' AS DATE), N'Associate Professor', N'Permanent', N'M.Tech (CSE), Jadavpur Univ.',   N'Algorithms and AI',     10.5, 18, CAST(0 AS BIT), N'Active', N'CSE-FAC-204'),
        (@CseDeptId, N'FAC-CSE-003', N'Subhankar',  N'Roy',        N'Mr. Subhankar Roy',      N'subhankar.roy@vitmkolkata.edu.in',      N'+91-98300-11203', N'Male',   CAST('1991-11-08' AS DATE), CAST('2020-08-10' AS DATE), N'Assistant Professor', N'Permanent', N'M.Tech (IT), IIEST Shibpur',     N'Systems Programming',    6.0, 18, CAST(0 AS BIT), N'Active', N'CSE-LAB-108'),
        (@EceDeptId, N'FAC-ECE-001', N'Nandini',    N'Mukherjee',  N'Dr. Nandini Mukherjee',  N'nandini.mukherjee@vitmkolkata.edu.in',  N'+91-98300-11204', N'Female', CAST('1979-02-19' AS DATE), CAST('2013-07-15' AS DATE), N'Professor & HOD',    N'Permanent', N'Ph.D. (VLSI), IIT Delhi',        N'Embedded VLSI',         13.0, 14, CAST(1 AS BIT), N'Active', N'ECE-HOD-101'),
        (@BbaDeptId, N'FAC-BBA-001', N'Rajeshwari', N'Iyer',       N'Prof. Rajeshwari Iyer',  N'rajeshwari.iyer@vitmkolkata.edu.in',    N'+91-98300-11205', N'Female', CAST('1984-06-30' AS DATE), CAST('2018-07-01' AS DATE), N'Associate Professor', N'Permanent', N'MBA (Finance), IIM Calcutta',    N'Corporate Finance',      8.5, 18, CAST(1 AS BIT), N'Active', N'BBA-HOD-101'),
        (@CseDeptId, N'FAC-CSE-004', N'Kaushik',    N'Basu',       N'Dr. Kaushik Basu',       N'kaushik.basu@vitmkolkata.edu.in',       N'+91-98300-11206', N'Male',   CAST('1982-08-14' AS DATE), CAST('2015-08-01' AS DATE), N'Associate Professor', N'Permanent', N'Ph.D. (ML), ISI Kolkata',        N'Machine Learning',      11.0, 16, CAST(0 AS BIT), N'Active', N'CSE-FAC-209'),
        (@CseDeptId, N'FAC-CSE-005', N'Sohini',     N'Das',        N'Prof. Sohini Das',       N'sohini.das@vitmkolkata.edu.in',         N'+91-98300-11207', N'Female', CAST('1988-03-22' AS DATE), CAST('2019-07-10' AS DATE), N'Assistant Professor', N'Permanent', N'M.Tech (CS), NIT Durgapur',      N'Cloud & Security',       7.0, 18, CAST(0 AS BIT), N'Active', N'CSE-FAC-212'),
        (@CseDeptId, N'FAC-CSE-006', N'Raghav',     N'Kulkarni',   N'Prof. Raghav Kulkarni',  N'raghav.kulkarni@vitmkolkata.edu.in',    N'+91-98300-11208', N'Male',   CAST('1990-12-05' AS DATE), CAST('2021-01-12' AS DATE), N'Assistant Professor', N'Permanent', N'M.Tech (AI), IIT Madras',        N'Compiler & Systems',     5.5, 18, CAST(0 AS BIT), N'Active', N'CSE-LAB-110'),
        (@EceDeptId, N'FAC-ECE-002', N'Tapas',      N'Ghosh',      N'Dr. Tapas Ghosh',        N'tapas.ghosh@vitmkolkata.edu.in',        N'+91-98300-11209', N'Male',   CAST('1981-05-17' AS DATE), CAST('2014-07-01' AS DATE), N'Associate Professor', N'Permanent', N'Ph.D. (RF), IIT Bombay',         N'RF & Signal Processing',12.0, 16, CAST(0 AS BIT), N'Active', N'ECE-FAC-202'),
        (@EceDeptId, N'FAC-ECE-003', N'Maitreyee',  N'Saha',       N'Prof. Maitreyee Saha',   N'maitreyee.saha@vitmkolkata.edu.in',     N'+91-98300-11210', N'Female', CAST('1989-10-03' AS DATE), CAST('2020-01-20' AS DATE), N'Assistant Professor', N'Permanent', N'M.Tech (IoT), IIEST Shibpur',    N'Embedded IoT',           6.0, 18, CAST(0 AS BIT), N'Active', N'ECE-LAB-104'),
        (@BbaDeptId, N'FAC-BBA-002', N'Anirudh',    N'Mehta',      N'Dr. Anirudh Mehta',      N'anirudh.mehta@vitmkolkata.edu.in',      N'+91-98300-11211', N'Male',   CAST('1983-01-29' AS DATE), CAST('2017-07-15' AS DATE), N'Associate Professor', N'Permanent', N'Ph.D. (Economics), JNU Delhi',   N'Macroeconomics',         9.5, 16, CAST(0 AS BIT), N'Active', N'BBA-FAC-203'),
        (@BbaDeptId, N'FAC-BBA-003', N'Priyanka',   N'Menon',      N'Prof. Priyanka Menon',   N'priyanka.menon@vitmkolkata.edu.in',     N'+91-98300-11212', N'Female', CAST('1992-07-11' AS DATE), CAST('2022-07-01' AS DATE), N'Assistant Professor', N'Contract',  N'MBA (HR), XLRI Jamshedpur',      N'People Operations',      4.0, 18, CAST(0 AS BIT), N'Active', N'BBA-FAC-206')
    ) AS src ([DepartmentId], [EmployeeCode], [FirstName], [LastName], [FullName], [Email], [Phone], [Gender], [DateOfBirth], [DateOfJoining], [Designation], [EmploymentType], [Qualification], [Specialization], [ExperienceYears], [MaxWeeklyHours], [IsHod], [EmploymentStatus], [OfficeRoom])
    ON target.[EmployeeCode] = src.[EmployeeCode]
    WHEN NOT MATCHED THEN
        INSERT ([DepartmentId], [EmployeeCode], [FirstName], [LastName], [FullName], [Email], [Phone], [Gender], [DateOfBirth], [DateOfJoining], [Designation], [EmploymentType], [Qualification], [Specialization], [ExperienceYears], [MaxWeeklyHours], [IsHod], [EmploymentStatus], [OfficeRoom])
        VALUES (src.[DepartmentId], src.[EmployeeCode], src.[FirstName], src.[LastName], src.[FullName], src.[Email], src.[Phone], src.[Gender], src.[DateOfBirth], src.[DateOfJoining], src.[Designation], src.[EmploymentType], src.[Qualification], src.[Specialization], src.[ExperienceYears], src.[MaxWeeklyHours], src.[IsHod], src.[EmploymentStatus], src.[OfficeRoom]);
END

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @Sem1Id BIGINT = (SELECT [SemesterId] FROM [mst].[Semesters] WHERE [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1);
DECLARE @Fac1Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-001');
DECLARE @Fac2Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-002');
DECLARE @Fac3Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-003');
DECLARE @Fac4Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-ECE-001');
DECLARE @Fac5Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-BBA-001');

DECLARE @Cs101Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'CS101');
DECLARE @Cs191Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'CS191');
DECLARE @Ma101Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'MA101');
DECLARE @BtechCseId BIGINT = (SELECT [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');
DECLARE @SecAId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'A');
DECLARE @SecBId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'B');

IF @ActiveYearId IS NOT NULL AND @Fac1Id IS NOT NULL AND @Fac2Id IS NOT NULL AND @Fac3Id IS NOT NULL
BEGIN
    IF @Cs101Id IS NOT NULL AND @Cs191Id IS NOT NULL AND @Ma101Id IS NOT NULL AND @SecAId IS NOT NULL AND @SecBId IS NOT NULL
    BEGIN
        MERGE INTO [fac].[SubjectAllocations] AS target
        USING (VALUES
            (@Fac1Id, @Cs101Id, @SecAId, @ActiveYearId, @Sem1Id, 1, N'Primary', 4.0, N'Seeded CSE Sem 1 Sec A theory'),
            (@Fac2Id, @Cs101Id, @SecBId, @ActiveYearId, @Sem1Id, 1, N'Primary', 4.0, N'Seeded CSE Sem 1 Sec B theory'),
            (@Fac2Id, @Ma101Id, @SecAId, @ActiveYearId, @Sem1Id, 1, N'Primary', 4.0, N'Seeded CSE Sem 1 Sec A maths'),
            (@Fac3Id, @Cs191Id, @SecAId, @ActiveYearId, @Sem1Id, 1, N'Primary', 4.0, N'Seeded CSE Sem 1 Sec A lab'),
            (@Fac3Id, @Cs191Id, @SecBId, @ActiveYearId, @Sem1Id, 1, N'Primary', 4.0, N'Seeded CSE Sem 1 Sec B lab')
        ) AS src ([FacultyId], [CourseId], [SectionId], [AcademicYearId], [SemesterId], [SemesterNumber], [RoleType], [WeeklyHours], [Remarks])
        ON target.[FacultyId] = src.[FacultyId]
           AND target.[CourseId] = src.[CourseId]
           AND target.[SectionId] = src.[SectionId]
           AND target.[AcademicYearId] = src.[AcademicYearId]
           AND target.[SemesterNumber] = src.[SemesterNumber]
        WHEN NOT MATCHED THEN
            INSERT ([FacultyId], [CourseId], [SectionId], [AcademicYearId], [SemesterId], [SemesterNumber], [RoleType], [WeeklyHours], [Remarks], [IsActive])
            VALUES (src.[FacultyId], src.[CourseId], src.[SectionId], src.[AcademicYearId], src.[SemesterId], src.[SemesterNumber], src.[RoleType], src.[WeeklyHours], src.[Remarks], 1);

        MERGE INTO [fac].[FacultyFeedback] AS target
        USING (VALUES
            (@Fac1Id, @Cs101Id, @SecAId, @ActiveYearId, 1, N'SEED_HASH_FAC1_CS101_001', 5, 5, 5, 5, CAST(5.00 AS DECIMAL(3, 2)), N'Clear explanation of pointers and memory concepts.'),
            (@Fac1Id, @Cs101Id, @SecAId, @ActiveYearId, 1, N'SEED_HASH_FAC1_CS101_002', 5, 4, 5, 5, CAST(4.75 AS DECIMAL(3, 2)), N'Well-structured problem solving sessions.'),
            (@Fac2Id, @Cs101Id, @SecBId, @ActiveYearId, 1, N'SEED_HASH_FAC2_CS101_001', 4, 5, 5, 4, CAST(4.50 AS DECIMAL(3, 2)), N'Consistent pace and helpful lab examples.')
        ) AS src ([FacultyId], [CourseId], [SectionId], [AcademicYearId], [SemesterNumber], [SubmissionHash], [TeachingClarityRating], [PunctualityRating], [SubjectKnowledgeRating], [InteractionRating], [OverallRating], [Comments])
        ON target.[FacultyId] = src.[FacultyId]
           AND target.[CourseId] = src.[CourseId]
           AND target.[AcademicYearId] = src.[AcademicYearId]
           AND target.[SemesterNumber] = src.[SemesterNumber]
           AND target.[SubmissionHash] = src.[SubmissionHash]
        WHEN NOT MATCHED THEN
            INSERT ([FacultyId], [CourseId], [SectionId], [AcademicYearId], [SemesterNumber], [SubmissionHash], [TeachingClarityRating], [PunctualityRating], [SubjectKnowledgeRating], [InteractionRating], [OverallRating], [Comments])
            VALUES (src.[FacultyId], src.[CourseId], src.[SectionId], src.[AcademicYearId], src.[SemesterNumber], src.[SubmissionHash], src.[TeachingClarityRating], src.[PunctualityRating], src.[SubjectKnowledgeRating], src.[InteractionRating], src.[OverallRating], src.[Comments]);
    END

    DECLARE @ClId BIGINT = (SELECT [LeaveTypeId] FROM [fac].[LeaveTypes] WHERE [LeaveCode] = N'CL');
    DECLARE @OdId BIGINT = (SELECT [LeaveTypeId] FROM [fac].[LeaveTypes] WHERE [LeaveCode] = N'OD');

    -- Provision default leave balances idempotently for all seeded active faculty.
    MERGE INTO [fac].[LeaveBalances] AS target
    USING (
        SELECT
            f.[FacultyId],
            @ActiveYearId AS [AcademicYearId],
            lt.[LeaveTypeId],
            lt.[DefaultAnnualQuota] AS [AllocatedDays],
            CAST(CASE WHEN f.[FacultyId] = @Fac2Id AND lt.[LeaveCode] = N'CL' THEN 2.0 ELSE 0.0 END AS DECIMAL(5, 1)) AS [UsedDays],
            CAST(CASE WHEN f.[FacultyId] = @Fac3Id AND lt.[LeaveCode] = N'OD' THEN 1.0 ELSE 0.0 END AS DECIMAL(5, 1)) AS [PendingDays]
        FROM [fac].[FacultyProfiles] AS f
        CROSS JOIN [fac].[LeaveTypes] AS lt
        WHERE f.[FacultyId] IN (@Fac1Id, @Fac2Id, @Fac3Id, @Fac4Id, @Fac5Id)
          AND lt.[IsActive] = 1
    ) AS src
    ON target.[FacultyId] = src.[FacultyId]
       AND target.[AcademicYearId] = src.[AcademicYearId]
       AND target.[LeaveTypeId] = src.[LeaveTypeId]
    WHEN NOT MATCHED THEN
        INSERT ([FacultyId], [AcademicYearId], [LeaveTypeId], [AllocatedDays], [CarriedForwardDays], [UsedDays], [PendingDays])
        VALUES (src.[FacultyId], src.[AcademicYearId], src.[LeaveTypeId], src.[AllocatedDays], 0.0, src.[UsedDays], src.[PendingDays]);

    IF @ClId IS NOT NULL AND @OdId IS NOT NULL
    BEGIN
        MERGE INTO [fac].[FacultyLeaveRequests] AS target
        USING (VALUES
            (@Fac2Id, @ActiveYearId, @ClId, CAST('2026-10-12' AS DATE), CAST('2026-10-13' AS DATE), 2.0, CAST(0 AS BIT), N'Family religious ceremony in Kolkata', @Fac1Id, N'Approved', N'HOD', N'Approved; Prof. Chatterjee covering Sec B'),
            (@Fac3Id, @ActiveYearId, @OdId, CAST('2026-11-18' AS DATE), CAST('2026-11-18' AS DATE), 1.0, CAST(0 AS BIT), N'Attending AICTE Faculty Development Workshop at IIT KGP', NULL, N'Pending', NULL, NULL)
        ) AS src ([FacultyId], [AcademicYearId], [LeaveTypeId], [FromDate], [ToDate], [TotalDays], [IsHalfDay], [Reason], [SubstituteFacultyId], [Status], [ReviewedByRole], [ReviewerRemarks])
        ON target.[FacultyId] = src.[FacultyId]
           AND target.[AcademicYearId] = src.[AcademicYearId]
           AND target.[LeaveTypeId] = src.[LeaveTypeId]
           AND target.[FromDate] = src.[FromDate]
           AND target.[ToDate] = src.[ToDate]
        WHEN NOT MATCHED THEN
            INSERT ([FacultyId], [AcademicYearId], [LeaveTypeId], [FromDate], [ToDate], [TotalDays], [IsHalfDay], [Reason], [SubstituteFacultyId], [Status], [ReviewedByRole], [ReviewerRemarks], [ReviewedAtUtc])
            VALUES (src.[FacultyId], src.[AcademicYearId], src.[LeaveTypeId], src.[FromDate], src.[ToDate], src.[TotalDays], src.[IsHalfDay], src.[Reason], src.[SubstituteFacultyId], src.[Status], src.[ReviewedByRole], src.[ReviewerRemarks], CASE WHEN src.[Status] = N'Approved' THEN SYSUTCDATETIME() ELSE NULL END);
    END

    -- Link seeded faculty & HOD login accounts to FAC-CSE-001 so Faculty/Attendance/Timetable RBAC self-scope works end-to-end.
    UPDATE [auth].[Users]
    SET [FacultyId]    = @Fac1Id,
        [DepartmentId] = @CseDeptId
    WHERE [Username] IN (N'faculty.amit', N'hod.arindam')
      AND ([FacultyId] IS NULL OR [FacultyId] <> @Fac1Id OR [DepartmentId] IS NULL OR [DepartmentId] <> @CseDeptId);
END

PRINT N'[05_Faculty_Seed] Idempotent Indian Faculty and Staff baseline applied.';
GO
