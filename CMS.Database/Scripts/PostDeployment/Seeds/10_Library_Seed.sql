-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Indian Library borrowing policies, catalogue titles, physical copies, members, and sample loans (FR-LIB-01..04).

DECLARE @CseDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'CSE');
DECLARE @MathDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'MATH');
DECLARE @Fac1Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-001');

-- 1. Borrowing Policies (INR daily fines)
MERGE INTO [lib].[BorrowingPolicies] AS target
USING (VALUES
    (N'Student', 4,  14, 1, CAST(5.00 AS DECIMAL(8, 2)), 0, 1),
    (N'Faculty', 10, 30, 2, CAST(0.00 AS DECIMAL(8, 2)), 7, 1),
    (N'Staff',   5,  21, 1, CAST(2.00 AS DECIMAL(8, 2)), 2, 1)
) AS src ([MemberType], [MaxBooksAllowed], [LoanDays], [MaxRenewals], [FinePerDayInr], [GraceDays], [IsActive])
ON target.[MemberType] = src.[MemberType]
WHEN MATCHED THEN
    UPDATE SET
        [MaxBooksAllowed] = src.[MaxBooksAllowed],
        [LoanDays]        = src.[LoanDays],
        [MaxRenewals]     = src.[MaxRenewals],
        [FinePerDayInr]   = src.[FinePerDayInr],
        [GraceDays]       = src.[GraceDays],
        [IsActive]        = src.[IsActive]
WHEN NOT MATCHED THEN
    INSERT ([MemberType], [MaxBooksAllowed], [LoanDays], [MaxRenewals], [FinePerDayInr], [GraceDays], [IsActive])
    VALUES (src.[MemberType], src.[MaxBooksAllowed], src.[LoanDays], src.[MaxRenewals], src.[FinePerDayInr], src.[GraceDays], src.[IsActive]);

-- 2. Book Catalogue (Indian & Standard Engineering Titles)
MERGE INTO [lib].[Books] AS target
USING (VALUES
    (N'9780198099307', N'Data Structures Using C',             N'Reema Thareja',                                N'Oxford University Press India', 2014, N'Computer Science', @CseDeptId,  N'CSE-RACK-A1', CAST(650.00 AS DECIMAL(10, 2))),
    (N'9780262046305', N'Introduction to Algorithms',          N'Thomas H. Cormen, Charles E. Leiserson',       N'MIT Press',                     2022, N'Algorithms',       @CseDeptId,  N'CSE-RACK-A2', CAST(1250.00 AS DECIMAL(10, 2))),
    (N'9781260575040', N'Database System Concepts',            N'Abraham Silberschatz, Henry F. Korth',         N'McGraw Hill',                   2020, N'Databases',        @CseDeptId,  N'CSE-RACK-B1', CAST(950.00 AS DECIMAL(10, 2))),
    (N'9781119800361', N'Operating System Concepts',           N'Abraham Silberschatz, Peter B. Galvin',        N'Wiley',                         2021, N'Systems',          @CseDeptId,  N'CSE-RACK-B2', CAST(990.00 AS DECIMAL(10, 2))),
    (N'9788174091956', N'Higher Engineering Mathematics',      N'B. S. Grewal',                                 N'Khanna Publishers',             2020, N'Mathematics',      @MathDeptId, N'MAT-RACK-C1', CAST(750.00 AS DECIMAL(10, 2)))
) AS src ([ISBN13], [Title], [Authors], [Publisher], [PublicationYear], [Category], [DepartmentId], [ShelfLocation], [ReplacementCostInr])
ON target.[ISBN13] = src.[ISBN13]
WHEN NOT MATCHED THEN
    INSERT ([ISBN13], [Title], [Authors], [Publisher], [PublicationYear], [Category], [DepartmentId], [ShelfLocation], [ReplacementCostInr], [IsActive])
    VALUES (src.[ISBN13], src.[Title], src.[Authors], src.[Publisher], src.[PublicationYear], src.[Category], src.[DepartmentId], src.[ShelfLocation], src.[ReplacementCostInr], 1);

DECLARE @BookC BIGINT = (SELECT [BookId] FROM [lib].[Books] WHERE [ISBN13] = N'9780198099307');
DECLARE @BookAlgo BIGINT = (SELECT [BookId] FROM [lib].[Books] WHERE [ISBN13] = N'9780262046305');
DECLARE @BookDbms BIGINT = (SELECT [BookId] FROM [lib].[Books] WHERE [ISBN13] = N'9781260575040');
DECLARE @BookOs BIGINT = (SELECT [BookId] FROM [lib].[Books] WHERE [ISBN13] = N'9781119800361');
DECLARE @BookMath BIGINT = (SELECT [BookId] FROM [lib].[Books] WHERE [ISBN13] = N'9788174091956');

-- 3. Physical Copies
IF @BookC IS NOT NULL AND @BookAlgo IS NOT NULL AND @BookDbms IS NOT NULL AND @BookOs IS NOT NULL AND @BookMath IS NOT NULL
BEGIN
    MERGE INTO [lib].[BookCopies] AS target
    USING (VALUES
        (@BookC,    N'LIB-BC-1001', N'ACC-2026-1001', N'New',  N'Issued',    CAST('2026-07-01' AS DATE)),
        (@BookC,    N'LIB-BC-1002', N'ACC-2026-1002', N'Good', N'Available', CAST('2026-07-01' AS DATE)),
        (@BookAlgo, N'LIB-BC-1003', N'ACC-2026-1003', N'New',  N'Available', CAST('2026-07-01' AS DATE)),
        (@BookAlgo, N'LIB-BC-1004', N'ACC-2026-1004', N'Good', N'Available', CAST('2026-07-01' AS DATE)),
        (@BookDbms, N'LIB-BC-1005', N'ACC-2026-1005', N'Good', N'Available', CAST('2026-07-01' AS DATE)),
        (@BookOs,   N'LIB-BC-1006', N'ACC-2026-1006', N'New',  N'Available', CAST('2026-07-01' AS DATE)),
        (@BookMath, N'LIB-BC-1007', N'ACC-2026-1007', N'Good', N'Available', CAST('2026-07-01' AS DATE))
    ) AS src ([BookId], [Barcode], [AccessionNo], [ConditionStatus], [CopyStatus], [AcquiredDate])
    ON target.[Barcode] = src.[Barcode]
    WHEN NOT MATCHED THEN
        INSERT ([BookId], [Barcode], [AccessionNo], [ConditionStatus], [CopyStatus], [AcquiredDate])
        VALUES (src.[BookId], src.[Barcode], src.[AccessionNo], src.[ConditionStatus], src.[CopyStatus], src.[AcquiredDate]);
END

-- 4. Library Members
MERGE INTO [lib].[LibraryMembers] AS target
USING (VALUES
    (N'LIB-STU-1001', N'Student', CAST(1001 AS BIGINT), CAST(NULL AS BIGINT), N'Rahul Sharma',           N'rahul.sharma@vitmkolkata.edu.in',    N'+919830021001', @CseDeptId),
    (N'LIB-STU-1002', N'Student', CAST(1002 AS BIGINT), CAST(NULL AS BIGINT), N'Priya Banerjee',         N'priya.banerjee@vitmkolkata.edu.in',  N'+919830021002', @CseDeptId),
    (N'LIB-STU-1003', N'Student', CAST(1003 AS BIGINT), CAST(NULL AS BIGINT), N'Amitava Roy',            N'amitava.roy@vitmkolkata.edu.in',     N'+919830021003', @CseDeptId),
    (N'LIB-FAC-001',  N'Faculty', CAST(NULL AS BIGINT), @Fac1Id,              N'Dr. Arindam Chatterjee', N'arindam.c@vitmkolkata.edu.in',       N'+919830011001', @CseDeptId)
) AS src ([MemberCode], [MemberType], [StudentId], [FacultyId], [FullName], [Email], [Mobile], [DepartmentId])
ON target.[MemberCode] = src.[MemberCode]
WHEN NOT MATCHED THEN
    INSERT ([MemberCode], [MemberType], [StudentId], [FacultyId], [FullName], [Email], [Mobile], [DepartmentId], [IsBlocked], [IsActive])
    VALUES (src.[MemberCode], src.[MemberType], src.[StudentId], src.[FacultyId], src.[FullName], src.[Email], src.[Mobile], src.[DepartmentId], 0, 1);

-- 5. Sample Active Loan & Reservation
DECLARE @Copy1Id BIGINT = (SELECT [CopyId] FROM [lib].[BookCopies] WHERE [Barcode] = N'LIB-BC-1001');
DECLARE @RahulMemberId BIGINT = (SELECT [MemberId] FROM [lib].[LibraryMembers] WHERE [MemberCode] = N'LIB-STU-1001');
DECLARE @PriyaMemberId BIGINT = (SELECT [MemberId] FROM [lib].[LibraryMembers] WHERE [MemberCode] = N'LIB-STU-1002');

IF @Copy1Id IS NOT NULL AND @BookC IS NOT NULL AND @RahulMemberId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [lib].[BookLoans] WHERE [CopyId] = @Copy1Id AND [LoanStatus] = N'Active')
BEGIN
    INSERT INTO [lib].[BookLoans] ([CopyId], [BookId], [MemberId], [IssuedAtUtc], [DueDateUtc], [RenewalCount], [LoanStatus], [Remarks])
    VALUES (@Copy1Id, @BookC, @RahulMemberId, DATEADD(DAY, -3, SYSUTCDATETIME()), DATEADD(DAY, 11, SYSUTCDATETIME()), 0, N'Active', N'Initial semester textbook issue');
END

IF @BookAlgo IS NOT NULL AND @PriyaMemberId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [lib].[BookReservations] WHERE [BookId] = @BookAlgo AND [MemberId] = @PriyaMemberId AND [Status] = N'Pending')
BEGIN
    INSERT INTO [lib].[BookReservations] ([BookId], [MemberId], [Status])
    VALUES (@BookAlgo, @PriyaMemberId, N'Pending');
END

PRINT N'[10_Library_Seed] Idempotent Indian Library baseline applied.';
GO
