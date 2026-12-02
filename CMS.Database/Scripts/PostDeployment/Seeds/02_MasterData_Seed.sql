-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Idempotent MERGE seed data for Indian academic master data (FR-MST-01..04, CR #2).

MERGE INTO [mst].[InstitutionProfile] AS target
USING (SELECT N'VITM-KOL' AS [InstitutionCode]) AS src
ON target.[InstitutionCode] = src.[InstitutionCode]
WHEN NOT MATCHED THEN
    INSERT
    (
        [InstitutionCode],
        [InstitutionName],
        [ShortName],
        [AffiliationNo],
        [AicteCode],
        [WebsiteUrl],
        [Email],
        [Phone],
        [AddressLine1],
        [City],
        [State],
        [PinCode],
        [DefaultCurrency],
        [DateDisplayFormat]
    )
    VALUES
    (
        N'VITM-KOL',
        N'Vidyasagar Institute of Technology and Management',
        N'VITM Kolkata',
        N'WBUT-AFF-2026-104',
        N'1-931845201',
        N'https://vitmkolkata.edu.in',
        N'registrar@vitmkolkata.edu.in',
        N'+91-33-2357-4100',
        N'Sector V, Salt Lake Electronics Complex',
        N'Kolkata',
        N'West Bengal',
        N'700091',
        N'INR',
        N'dd-MMM-yyyy'
    );

MERGE INTO [mst].[AcademicYears] AS target
USING (VALUES
    (N'2026-27', N'Academic Year 2026-27', CAST('2026-07-01' AS DATE), CAST('2027-06-30' AS DATE), N'AcademicActive', CAST(1 AS BIT)),
    (N'2027-28', N'Academic Year 2027-28', CAST('2027-07-01' AS DATE), CAST('2028-06-30' AS DATE), N'AdmissionsOpen', CAST(0 AS BIT))
) AS src ([YearCode], [YearName], [StartDate], [EndDate], [LifecycleState], [IsCurrentDefault])
ON target.[YearCode] = src.[YearCode]
WHEN NOT MATCHED THEN
    INSERT ([YearCode], [YearName], [StartDate], [EndDate], [LifecycleState], [IsCurrentDefault])
    VALUES (src.[YearCode], src.[YearName], src.[StartDate], src.[EndDate], src.[LifecycleState], src.[IsCurrentDefault]);

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');

IF @ActiveYearId IS NOT NULL
BEGIN
    MERGE INTO [mst].[Semesters] AS target
    USING (VALUES
        (@ActiveYearId, 1, N'Semester 1 (Odd)',  CAST('2026-07-15' AS DATE), CAST('2026-12-20' AS DATE)),
        (@ActiveYearId, 2, N'Semester 2 (Even)', CAST('2027-01-11' AS DATE), CAST('2027-06-15' AS DATE))
    ) AS src ([AcademicYearId], [SemesterNumber], [SemesterName], [StartDate], [EndDate])
    ON target.[AcademicYearId] = src.[AcademicYearId] AND target.[SemesterNumber] = src.[SemesterNumber]
    WHEN NOT MATCHED THEN
        INSERT ([AcademicYearId], [SemesterNumber], [SemesterName], [StartDate], [EndDate], [IsActive])
        VALUES (src.[AcademicYearId], src.[SemesterNumber], src.[SemesterName], src.[StartDate], src.[EndDate], 1);

    MERGE INTO [mst].[Holidays] AS target
    USING (VALUES
        (@ActiveYearId, CAST('2026-08-15' AS DATE), N'Independence Day',    N'National'),
        (@ActiveYearId, CAST('2026-10-02' AS DATE), N'Gandhi Jayanti',      N'National'),
        (@ActiveYearId, CAST('2026-10-19' AS DATE), N'Durga Puja Ashtami',  N'State'),
        (@ActiveYearId, CAST('2027-01-26' AS DATE), N'Republic Day',        N'National')
    ) AS src ([AcademicYearId], [HolidayDate], [HolidayName], [HolidayType])
    ON target.[AcademicYearId] = src.[AcademicYearId] AND target.[HolidayDate] = src.[HolidayDate]
    WHEN NOT MATCHED THEN
        INSERT ([AcademicYearId], [HolidayDate], [HolidayName], [HolidayType], [IsActive])
        VALUES (src.[AcademicYearId], src.[HolidayDate], src.[HolidayName], src.[HolidayType], 1);
END

MERGE INTO [mst].[Departments] AS target
USING (VALUES
    (N'CSE', N'Computer Science and Engineering',    N'CSE', 1),
    (N'ECE', N'Electronics and Communication Engg.', N'ECE', 1),
    (N'ME',  N'Mechanical Engineering',              N'ME',  1),
    (N'BBA', N'School of Management Studies',        N'BBA', 1)
) AS src ([DepartmentCode], [DepartmentName], [ShortName], [IsAcademic])
ON target.[DepartmentCode] = src.[DepartmentCode]
WHEN NOT MATCHED THEN
    INSERT ([DepartmentCode], [DepartmentName], [ShortName], [IsAcademic], [IsActive])
    VALUES (src.[DepartmentCode], src.[DepartmentName], src.[ShortName], src.[IsAcademic], 1);

DECLARE @CseDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'CSE');
DECLARE @EceDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'ECE');
DECLARE @BbaDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'BBA');

IF @CseDeptId IS NOT NULL AND @EceDeptId IS NOT NULL AND @BbaDeptId IS NOT NULL
BEGIN
    MERGE INTO [mst].[Programs] AS target
    USING (VALUES
        (@CseDeptId, N'BTECH-CSE', N'B.Tech in Computer Science and Engineering', N'UG', 4, 8, 120),
        (@EceDeptId, N'BTECH-ECE', N'B.Tech in Electronics and Communication',    N'UG', 4, 8, 60),
        (@BbaDeptId, N'BBA-GEN',   N'Bachelor of Business Administration',        N'UG', 3, 6, 60)
    ) AS src ([DepartmentId], [ProgramCode], [ProgramName], [DegreeLevel], [DurationYears], [TotalSemesters], [IntakeCapacity])
    ON target.[ProgramCode] = src.[ProgramCode]
    WHEN NOT MATCHED THEN
        INSERT ([DepartmentId], [ProgramCode], [ProgramName], [DegreeLevel], [DurationYears], [TotalSemesters], [IntakeCapacity], [IsActive])
        VALUES (src.[DepartmentId], src.[ProgramCode], src.[ProgramName], src.[DegreeLevel], src.[DurationYears], src.[TotalSemesters], src.[IntakeCapacity], 1);
END

DECLARE @BtechCseId BIGINT = (SELECT [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');

IF @BtechCseId IS NOT NULL
BEGIN
    MERGE INTO [mst].[Regulations] AS target
    USING (SELECT @BtechCseId AS [ProgramId], N'R2026-CSE' AS [RegulationCode]) AS src
    ON target.[RegulationCode] = src.[RegulationCode]
    WHEN NOT MATCHED THEN
        INSERT ([ProgramId], [RegulationCode], [RegulationName], [EffectiveFromYear], [MinAttendancePercent], [CondonationMinPercent], [PassMinTotalPercent], [IsActive])
        VALUES (@BtechCseId, N'R2026-CSE', N'CBCS Regulation 2026 (B.Tech CSE)', 2026, 75.00, 65.00, 40.00, 1);

    DECLARE @RegId BIGINT = (SELECT [RegulationId] FROM [mst].[Regulations] WHERE [RegulationCode] = N'R2026-CSE');
    IF @RegId IS NOT NULL
    BEGIN
        MERGE INTO [mst].[GradingSchemeEntries] AS target
        USING (VALUES
            (@RegId, N'O',  10.00, 90.00, 100.00, CAST(1 AS BIT), N'Outstanding'),
            (@RegId, N'A+',  9.00, 80.00,  89.99, CAST(1 AS BIT), N'Excellent'),
            (@RegId, N'A',   8.00, 70.00,  79.99, CAST(1 AS BIT), N'Very Good'),
            (@RegId, N'B+',  7.00, 60.00,  69.99, CAST(1 AS BIT), N'Good'),
            (@RegId, N'B',   6.00, 50.00,  59.99, CAST(1 AS BIT), N'Above Average'),
            (@RegId, N'C',   5.00, 45.00,  49.99, CAST(1 AS BIT), N'Average'),
            (@RegId, N'P',   4.00, 40.00,  44.99, CAST(1 AS BIT), N'Pass'),
            (@RegId, N'F',   0.00,  0.00,  39.99, CAST(0 AS BIT), N'Fail / Arrear')
        ) AS src ([RegulationId], [GradeLetter], [GradePoint], [MinPercent], [MaxPercent], [IsPassGrade], [Description])
        ON target.[RegulationId] = src.[RegulationId] AND target.[GradeLetter] = src.[GradeLetter]
        WHEN NOT MATCHED THEN
            INSERT ([RegulationId], [GradeLetter], [GradePoint], [MinPercent], [MaxPercent], [IsPassGrade], [Description])
            VALUES (src.[RegulationId], src.[GradeLetter], src.[GradePoint], src.[MinPercent], src.[MaxPercent], src.[IsPassGrade], src.[Description]);
    END

    IF @CseDeptId IS NOT NULL
    BEGIN
        MERGE INTO [mst].[Courses] AS target
        USING (VALUES
            (@CseDeptId, @BtechCseId, N'CS101',  N'Programming for Problem Solving',     N'Theory', 1, 4.00, 40, 60),
            (@CseDeptId, @BtechCseId, N'CS191',  N'Programming Lab (C and Python)',      N'Lab',    1, 2.00, 40, 60),
            (@CseDeptId, @BtechCseId, N'MA101',  N'Engineering Mathematics I',           N'Theory', 1, 4.00, 40, 60),
            (@CseDeptId, @BtechCseId, N'CS201',  N'Data Structures and Algorithms',      N'Theory', 2, 4.00, 40, 60)
        ) AS src ([DepartmentId], [ProgramId], [CourseCode], [CourseTitle], [CourseType], [SemesterNumber], [Credits], [MaxInternalMarks], [MaxExternalMarks])
        ON target.[CourseCode] = src.[CourseCode]
        WHEN NOT MATCHED THEN
            INSERT ([DepartmentId], [ProgramId], [CourseCode], [CourseTitle], [CourseType], [SemesterNumber], [Credits], [MaxInternalMarks], [MaxExternalMarks], [IsActive])
            VALUES (src.[DepartmentId], src.[ProgramId], src.[CourseCode], src.[CourseTitle], src.[CourseType], src.[SemesterNumber], src.[Credits], src.[MaxInternalMarks], src.[MaxExternalMarks], 1);
    END

    IF @ActiveYearId IS NOT NULL
    BEGIN
        MERGE INTO [mst].[Sections] AS target
        USING (VALUES
            (@BtechCseId, @ActiveYearId, 1, N'A', N'2026-2030', 60),
            (@BtechCseId, @ActiveYearId, 1, N'B', N'2026-2030', 60)
        ) AS src ([ProgramId], [AcademicYearId], [SemesterNumber], [SectionCode], [BatchLabel], [MaxStrength])
        ON target.[ProgramId] = src.[ProgramId]
           AND target.[AcademicYearId] = src.[AcademicYearId]
           AND target.[SemesterNumber] = src.[SemesterNumber]
           AND target.[SectionCode] = src.[SectionCode]
        WHEN NOT MATCHED THEN
            INSERT ([ProgramId], [AcademicYearId], [SemesterNumber], [SectionCode], [BatchLabel], [MaxStrength], [IsActive])
            VALUES (src.[ProgramId], src.[AcademicYearId], src.[SemesterNumber], src.[SectionCode], src.[BatchLabel], src.[MaxStrength], 1);
    END
END

MERGE INTO [mst].[FeeHeads] AS target
USING (VALUES
    (N'TUITION',   N'Semester Tuition Fee',          N'Tuition',   CAST(0 AS BIT)),
    (N'EXAM',      N'University Examination Fee',    N'Exam',      CAST(0 AS BIT)),
    (N'CAUTION',   N'Refundable Caution Deposit',    N'Misc',      CAST(1 AS BIT)),
    (N'LIB-FINE',  N'Library Overdue and Lost Fine', N'Library',   CAST(0 AS BIT)),
    (N'HOSTEL',    N'Hostel Room and Mess Charge',   N'Hostel',    CAST(0 AS BIT)),
    (N'TRANSPORT', N'Bus Route Transport Fee',       N'Transport', CAST(0 AS BIT))
) AS src ([FeeHeadCode], [FeeHeadName], [Category], [IsRefundable])
ON target.[FeeHeadCode] = src.[FeeHeadCode]
WHEN NOT MATCHED THEN
    INSERT ([FeeHeadCode], [FeeHeadName], [Category], [IsRefundable], [IsActive])
    VALUES (src.[FeeHeadCode], src.[FeeHeadName], src.[Category], src.[IsRefundable], 1);

PRINT N'[02_MasterData_Seed] Idempotent Master Data baseline applied.';
GO
