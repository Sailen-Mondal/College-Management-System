-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Indian Exam Types, Semester 1 Exam Cycle, Date Sheet, and sample Marks (FR-EXM-01..08).

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @RegId BIGINT = (SELECT TOP (1) [RegulationId] FROM [mst].[Regulations] ORDER BY [RegulationId] ASC);
DECLARE @Cs101Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'CS101');
DECLARE @Fac1Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-001');
DECLARE @Room1Id BIGINT = (SELECT TOP (1) [RoomId] FROM [tt].[Rooms] WHERE [IsActive] = 1 ORDER BY [RoomId] ASC);

MERGE INTO [exam].[ExamTypes] AS target
USING (VALUES
    (N'CIA',    N'Continuous Internal Assessment', CAST(20.00 AS DECIMAL(5, 2)), CAST(20.00 AS DECIMAL(6, 2)),  CAST(40.00 AS DECIMAL(5, 2))),
    (N'MID',    N'Mid-Semester Examination',       CAST(20.00 AS DECIMAL(5, 2)), CAST(30.00 AS DECIMAL(6, 2)),  CAST(40.00 AS DECIMAL(5, 2))),
    (N'PRAC',   N'Practical / Lab Viva',           CAST(10.00 AS DECIMAL(5, 2)), CAST(50.00 AS DECIMAL(6, 2)),  CAST(40.00 AS DECIMAL(5, 2))),
    (N'SEMEND', N'End-Semester Theory Exam',       CAST(50.00 AS DECIMAL(5, 2)), CAST(100.00 AS DECIMAL(6, 2)), CAST(40.00 AS DECIMAL(5, 2)))
) AS src ([TypeCode], [TypeName], [WeightagePercent], [MaxMarks], [PassingPercent])
ON target.[TypeCode] = src.[TypeCode]
WHEN NOT MATCHED THEN
    INSERT ([TypeCode], [TypeName], [WeightagePercent], [MaxMarks], [PassingPercent], [IsActive])
    VALUES (src.[TypeCode], src.[TypeName], src.[WeightagePercent], src.[MaxMarks], src.[PassingPercent], 1);

IF @ActiveYearId IS NOT NULL AND @RegId IS NOT NULL
BEGIN
    MERGE INTO [exam].[ExamCycles] AS target
    USING (VALUES
        (N'DEC-2026-SEM1', N'Odd Semester 1 End-Term 2026', @ActiveYearId, 1, @RegId, CAST('2026-12-01' AS DATE), CAST('2026-12-20' AS DATE))
    ) AS src ([CycleCode], [CycleName], [AcademicYearId], [SemesterNumber], [RegulationId], [StartDate], [EndDate])
    ON target.[CycleCode] = src.[CycleCode]
    WHEN NOT MATCHED THEN
        INSERT ([CycleCode], [CycleName], [AcademicYearId], [SemesterNumber], [RegulationId], [StartDate], [EndDate], [ResultsPublished], [IsActive])
        VALUES (src.[CycleCode], src.[CycleName], src.[AcademicYearId], src.[SemesterNumber], src.[RegulationId], src.[StartDate], src.[EndDate], 0, 1);

    DECLARE @CycleId BIGINT = (SELECT [ExamCycleId] FROM [exam].[ExamCycles] WHERE [CycleCode] = N'DEC-2026-SEM1');
    DECLARE @SemEndId BIGINT = (SELECT [ExamTypeId] FROM [exam].[ExamTypes] WHERE [TypeCode] = N'SEMEND');

    IF @CycleId IS NOT NULL AND @SemEndId IS NOT NULL AND @Cs101Id IS NOT NULL AND @Room1Id IS NOT NULL AND @Fac1Id IS NOT NULL
    BEGIN
        MERGE INTO [exam].[ExamDateSheets] AS target
        USING (SELECT @CycleId AS [ExamCycleId], @SemEndId AS [ExamTypeId], @Cs101Id AS [CourseId]) AS src
        ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[ExamTypeId] = src.[ExamTypeId] AND target.[CourseId] = src.[CourseId]
        WHEN NOT MATCHED THEN
            INSERT ([ExamCycleId], [ExamTypeId], [CourseId], [ExamDate], [SessionSlot], [RoomId], [InvigilatorFacultyId])
            VALUES (@CycleId, @SemEndId, @Cs101Id, CAST('2026-12-05' AS DATE), N'FN', @Room1Id, @Fac1Id);

        MERGE INTO [exam].[ExamMarks] AS target
        USING (VALUES
            (@CycleId, @SemEndId, @Cs101Id, CAST(1001 AS BIGINT), N'VITM26CSE001', N'Rahul Sharma',   CAST(100.00 AS DECIMAL(6, 2)), CAST(88.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1002 AS BIGINT), N'VITM26CSE002', N'Priya Banerjee', CAST(100.00 AS DECIMAL(6, 2)), CAST(76.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1003 AS BIGINT), N'VITM26CSE003', N'Amitava Roy',    CAST(100.00 AS DECIMAL(6, 2)), CAST(64.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1004 AS BIGINT), N'VITM26CSE004', N'Sneha Mukherjee',CAST(100.00 AS DECIMAL(6, 2)), CAST(84.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1005 AS BIGINT), N'VITM26CSE005', N'Anirban Ghosh',  CAST(100.00 AS DECIMAL(6, 2)), CAST(71.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1006 AS BIGINT), N'VITM26CSE006', N'Riya Chatterjee',CAST(100.00 AS DECIMAL(6, 2)), CAST(91.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1007 AS BIGINT), N'VITM26CSE007', N'Sayan Dasgupta', CAST(100.00 AS DECIMAL(6, 2)), CAST(69.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1008 AS BIGINT), N'VITM26CSE008', N'Aarav Kulkarni', CAST(100.00 AS DECIMAL(6, 2)), CAST(82.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1009 AS BIGINT), N'VITM26CSE009', N'Ananya Sengupta',CAST(100.00 AS DECIMAL(6, 2)), CAST(93.00 AS DECIMAL(6, 2)), 0, 0),
            (@CycleId, @SemEndId, @Cs101Id, CAST(1010 AS BIGINT), N'VITM26CSE010', N'Rohan Deshmukh', CAST(100.00 AS DECIMAL(6, 2)), CAST(74.00 AS DECIMAL(6, 2)), 0, 0)
        ) AS src ([ExamCycleId], [ExamTypeId], [CourseId], [StudentId], [EnrolmentNo], [StudentName], [MaxMarks], [MarksObtained], [IsAbsent], [IsUfmHold])
        ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[ExamTypeId] = src.[ExamTypeId] AND target.[CourseId] = src.[CourseId] AND target.[StudentId] = src.[StudentId]
        WHEN NOT MATCHED THEN
            INSERT ([ExamCycleId], [ExamTypeId], [CourseId], [StudentId], [EnrolmentNo], [StudentName], [MaxMarks], [MarksObtained], [IsAbsent], [IsUfmHold], [IsLocked], [SubmittedByFacultyId])
            VALUES (src.[ExamCycleId], src.[ExamTypeId], src.[CourseId], src.[StudentId], src.[EnrolmentNo], src.[StudentName], src.[MaxMarks], src.[MarksObtained], src.[IsAbsent], src.[IsUfmHold], 0, @Fac1Id);

        MERGE INTO [exam].[HallTickets] AS target
        USING (VALUES
            (@CycleId, CAST(1001 AS BIGINT), N'VITM26CSE001', N'Rahul Sharma',    N'HT-1-VITM26CSE001', CAST(100.00 AS DECIMAL(5, 2)), N'Eligible', CAST(1 AS BIT), CAST(0 AS BIT), CAST(NULL AS NVARCHAR(300)), N'Issued'),
            (@CycleId, CAST(1002 AS BIGINT), N'VITM26CSE002', N'Priya Banerjee',  N'HT-1-VITM26CSE002', CAST(75.00 AS DECIMAL(5, 2)),  N'Eligible', CAST(1 AS BIT), CAST(0 AS BIT), CAST(NULL AS NVARCHAR(300)), N'Issued'),
            (@CycleId, CAST(1004 AS BIGINT), N'VITM26CSE004', N'Sneha Mukherjee', N'HT-1-VITM26CSE004', CAST(50.00 AS DECIMAL(5, 2)),  N'Detained', CAST(0 AS BIT), CAST(0 AS BIT), CAST(NULL AS NVARCHAR(300)), N'BlockedBoth')
        ) AS src ([ExamCycleId], [StudentId], [EnrolmentNo], [StudentName], [HallTicketNo], [AttendancePercent], [AttendanceStatus], [IsFeeCleared], [IsPrincipalOverride], [OverrideReason], [EligibilityStatus])
        ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[StudentId] = src.[StudentId]
        WHEN MATCHED AND target.[OverrideReason] = N'Medical condonation approved' THEN
            UPDATE SET
                target.[AttendancePercent]   = src.[AttendancePercent],
                target.[AttendanceStatus]    = src.[AttendanceStatus],
                target.[IsFeeCleared]        = src.[IsFeeCleared],
                target.[IsPrincipalOverride] = src.[IsPrincipalOverride],
                target.[OverrideReason]      = src.[OverrideReason],
                target.[EligibilityStatus]   = src.[EligibilityStatus],
                target.[IssuedAtUtc]         = SYSUTCDATETIME()
        WHEN NOT MATCHED THEN
            INSERT ([ExamCycleId], [StudentId], [EnrolmentNo], [StudentName], [HallTicketNo], [AttendancePercent], [AttendanceStatus], [IsFeeCleared], [IsPrincipalOverride], [OverrideReason], [EligibilityStatus])
            VALUES (src.[ExamCycleId], src.[StudentId], src.[EnrolmentNo], src.[StudentName], src.[HallTicketNo], src.[AttendancePercent], src.[AttendanceStatus], src.[IsFeeCleared], src.[IsPrincipalOverride], src.[OverrideReason], src.[EligibilityStatus]);

        MERGE INTO [exam].[StudentCourseResults] AS target
        USING (SELECT @CycleId AS [ExamCycleId], CAST(1001 AS BIGINT) AS [StudentId], @Cs101Id AS [CourseId]) AS src
        ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[StudentId] = src.[StudentId] AND target.[CourseId] = src.[CourseId]
        WHEN NOT MATCHED THEN
            INSERT ([ExamCycleId], [StudentId], [CourseId], [CourseCode], [CourseTitle], [Credits], [TotalWeightedMarks], [GradeLetter], [GradePoint], [IsPass], [IsBacklog], [IsUfmHold])
            VALUES (@CycleId, 1001, @Cs101Id, N'CS101', N'Programming for Problem Solving', 4.0, 88.00, N'A+', 9.00, 1, 0, 0);

        MERGE INTO [exam].[StudentSemesterResults] AS target
        USING (SELECT @CycleId AS [ExamCycleId], CAST(1001 AS BIGINT) AS [StudentId]) AS src
        ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[StudentId] = src.[StudentId]
        WHEN NOT MATCHED THEN
            INSERT ([ExamCycleId], [AcademicYearId], [SemesterNumber], [StudentId], [EnrolmentNo], [StudentName], [TotalCreditsRegistered], [TotalCreditsEarned], [Sgpa], [Cgpa], [BacklogCount], [ResultStatus], [IsPublished])
            VALUES (@CycleId, @ActiveYearId, 1, 1001, N'VITM26CSE001', N'Rahul Sharma', 4.0, 4.0, 9.00, 9.00, 0, N'Pass', 0);
    END
END

PRINT N'[08_Exams_Seed] Idempotent Indian Exams & Marks baseline applied.';
GO
