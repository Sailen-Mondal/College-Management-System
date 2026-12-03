-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Idempotent MERGE seed data for Indian Timetable period slots, rooms/labs, class entries with Lab Batch A/B/C and electives, and substitute arrangements (FR-TT-01..04).

-- 1. Seed canonical Indian college daily period slots and breaks (Mon-Sat working days: 1..6).
MERGE INTO [tt].[PeriodSlots] AS target
USING (VALUES
    (N'P1',    N'Period 1',       N'Day', 1, CAST('09:30:00' AS TIME(0)), CAST('10:25:00' AS TIME(0)), CAST(0 AS BIT), N'1,2,3,4,5,6'),
    (N'P2',    N'Period 2',       N'Day', 2, CAST('10:25:00' AS TIME(0)), CAST('11:20:00' AS TIME(0)), CAST(0 AS BIT), N'1,2,3,4,5,6'),
    (N'BRK1',  N'Morning Break',  N'Day', 3, CAST('11:20:00' AS TIME(0)), CAST('11:35:00' AS TIME(0)), CAST(1 AS BIT), N'1,2,3,4,5,6'),
    (N'P3',    N'Period 3',       N'Day', 4, CAST('11:35:00' AS TIME(0)), CAST('12:30:00' AS TIME(0)), CAST(0 AS BIT), N'1,2,3,4,5,6'),
    (N'P4',    N'Period 4',       N'Day', 5, CAST('12:30:00' AS TIME(0)), CAST('13:25:00' AS TIME(0)), CAST(0 AS BIT), N'1,2,3,4,5,6'),
    (N'LUNCH', N'Lunch Break',    N'Day', 6, CAST('13:25:00' AS TIME(0)), CAST('14:15:00' AS TIME(0)), CAST(1 AS BIT), N'1,2,3,4,5,6'),
    (N'P5',    N'Period 5',       N'Day', 7, CAST('14:15:00' AS TIME(0)), CAST('15:10:00' AS TIME(0)), CAST(0 AS BIT), N'1,2,3,4,5,6'),
    (N'P6',    N'Period 6',       N'Day', 8, CAST('15:10:00' AS TIME(0)), CAST('16:05:00' AS TIME(0)), CAST(0 AS BIT), N'1,2,3,4,5,6')
) AS src ([SlotCode], [SlotName], [ShiftName], [PeriodNumber], [StartTime], [EndTime], [IsBreak], [WorkingDaysCsv])
ON target.[SlotCode] = src.[SlotCode] AND target.[AcademicYearId] IS NULL
WHEN NOT MATCHED THEN
    INSERT ([AcademicYearId], [SlotCode], [SlotName], [ShiftName], [PeriodNumber], [StartTime], [EndTime], [IsBreak], [WorkingDaysCsv], [IsActive])
    VALUES (NULL, src.[SlotCode], src.[SlotName], src.[ShiftName], src.[PeriodNumber], src.[StartTime], src.[EndTime], src.[IsBreak], src.[WorkingDaysCsv], 1);

DECLARE @CseDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'CSE');
DECLARE @EceDeptId BIGINT = (SELECT [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'ECE');

-- 2. Seed Indian campus classrooms, computer labs, and central seminar hall.
MERGE INTO [tt].[Rooms] AS target
USING (VALUES
    (@CseDeptId, N'AB1-201',    N'Academic Block 1 - Room 201',        N'Academic Block 1',          N'2nd Floor',    N'Classroom',   65, CAST(1 AS BIT), CAST(0 AS BIT)),
    (@CseDeptId, N'AB1-202',    N'Academic Block 1 - Room 202',        N'Academic Block 1',          N'2nd Floor',    N'Classroom',   65, CAST(1 AS BIT), CAST(0 AS BIT)),
    (@CseDeptId, N'CSE-LAB-1',  N'Computing Lab 1 (Turing)',           N'Technology Annex',          N'1st Floor',    N'Lab',         30, CAST(1 AS BIT), CAST(1 AS BIT)),
    (@CseDeptId, N'CSE-LAB-2',  N'Computing Lab 2 (Ramanujan)',        N'Technology Annex',          N'1st Floor',    N'Lab',         30, CAST(1 AS BIT), CAST(1 AS BIT)),
    (@EceDeptId, N'ECE-LAB-1',  N'Embedded and VLSI Lab',              N'Electronics Block',         N'Ground Floor', N'Lab',         30, CAST(1 AS BIT), CAST(1 AS BIT)),
    (NULL,       N'SEM-HALL-1', N'Vidyasagar Central Seminar Hall',    N'Main Administrative Block', N'3rd Floor',    N'SeminarHall', 150, CAST(1 AS BIT), CAST(0 AS BIT))
) AS src ([DepartmentId], [RoomCode], [RoomName], [BuildingName], [FloorLabel], [RoomType], [Capacity], [HasProjector], [HasComputers])
ON target.[RoomCode] = src.[RoomCode]
WHEN NOT MATCHED THEN
    INSERT ([DepartmentId], [RoomCode], [RoomName], [BuildingName], [FloorLabel], [RoomType], [Capacity], [HasProjector], [HasComputers], [IsActive])
    VALUES (src.[DepartmentId], src.[RoomCode], src.[RoomName], src.[BuildingName], src.[FloorLabel], src.[RoomType], src.[Capacity], src.[HasProjector], src.[HasComputers], 1);

-- 3. Seed clash-free weekly timetable entries for BTECH-CSE Sem 1 Sec A & Sec B (including Lab Batch A/B/C splits & open elective).
DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @Sem1Id BIGINT = (SELECT [SemesterId] FROM [mst].[Semesters] WHERE [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1);
DECLARE @BtechCseId BIGINT = (SELECT [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');
DECLARE @SecAId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'A');
DECLARE @SecBId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'B');

DECLARE @Cs101Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'CS101');
DECLARE @Cs191Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'CS191');
DECLARE @Ma101Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'MA101');

DECLARE @Fac1Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-001');
DECLARE @Fac2Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-002');
DECLARE @Fac3Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-003');
DECLARE @Fac4Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-ECE-001');

DECLARE @Room201Id BIGINT = (SELECT [RoomId] FROM [tt].[Rooms] WHERE [RoomCode] = N'AB1-201');
DECLARE @Room202Id BIGINT = (SELECT [RoomId] FROM [tt].[Rooms] WHERE [RoomCode] = N'AB1-202');
DECLARE @Lab1Id BIGINT = (SELECT [RoomId] FROM [tt].[Rooms] WHERE [RoomCode] = N'CSE-LAB-1');
DECLARE @Lab2Id BIGINT = (SELECT [RoomId] FROM [tt].[Rooms] WHERE [RoomCode] = N'CSE-LAB-2');
DECLARE @SemHallId BIGINT = (SELECT [RoomId] FROM [tt].[Rooms] WHERE [RoomCode] = N'SEM-HALL-1');

DECLARE @P1Id BIGINT = (SELECT [PeriodSlotId] FROM [tt].[PeriodSlots] WHERE [SlotCode] = N'P1' AND [AcademicYearId] IS NULL);
DECLARE @P2Id BIGINT = (SELECT [PeriodSlotId] FROM [tt].[PeriodSlots] WHERE [SlotCode] = N'P2' AND [AcademicYearId] IS NULL);
DECLARE @P3Id BIGINT = (SELECT [PeriodSlotId] FROM [tt].[PeriodSlots] WHERE [SlotCode] = N'P3' AND [AcademicYearId] IS NULL);
DECLARE @P4Id BIGINT = (SELECT [PeriodSlotId] FROM [tt].[PeriodSlots] WHERE [SlotCode] = N'P4' AND [AcademicYearId] IS NULL);
DECLARE @P5Id BIGINT = (SELECT [PeriodSlotId] FROM [tt].[PeriodSlots] WHERE [SlotCode] = N'P5' AND [AcademicYearId] IS NULL);

IF @ActiveYearId IS NOT NULL AND @SecAId IS NOT NULL AND @SecBId IS NOT NULL
   AND @Cs101Id IS NOT NULL AND @Cs191Id IS NOT NULL AND @Ma101Id IS NOT NULL
   AND @Fac1Id IS NOT NULL AND @Fac2Id IS NOT NULL AND @Fac3Id IS NOT NULL AND @Fac4Id IS NOT NULL
   AND @Room201Id IS NOT NULL AND @Room202Id IS NOT NULL AND @Lab1Id IS NOT NULL AND @Lab2Id IS NOT NULL AND @SemHallId IS NOT NULL
   AND @P1Id IS NOT NULL AND @P2Id IS NOT NULL AND @P3Id IS NOT NULL AND @P4Id IS NOT NULL AND @P5Id IS NOT NULL
BEGIN
    MERGE INTO [tt].[TimetableEntries] AS target
    USING (VALUES
        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Cs101Id, @Fac1Id, @Room201Id, @P1Id, CAST(1 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Mon P1 CSE Sem 1 Sec A'),
        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Cs191Id, @Fac3Id, @Lab1Id,    @P2Id, CAST(1 AS TINYINT), N'Lab',      N'A',   NULL,              N'Seeded Mon P2 CSE Sec A Lab Batch A'),
        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Cs191Id, @Fac4Id, @Lab2Id,    @P2Id, CAST(1 AS TINYINT), N'Lab',      N'B',   NULL,              N'Seeded Mon P2 CSE Sec A Lab Batch B'),
        (@ActiveYearId, @Sem1Id, 1, @SecBId, @Cs101Id, @Fac2Id, @Room202Id, @P2Id, CAST(1 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Mon P2 CSE Sem 1 Sec B'),
        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Ma101Id, @Fac2Id, @Room201Id, @P3Id, CAST(1 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Mon P3 CSE Sem 1 Sec A'),
        (@ActiveYearId, @Sem1Id, 1, @SecBId, @Cs191Id, @Fac3Id, @Lab1Id,    @P4Id, CAST(1 AS TINYINT), N'Lab',      N'A',   NULL,              N'Seeded Mon P4 CSE Sec B Lab Batch A'),

        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Cs101Id, @Fac1Id, @Room201Id, @P1Id, CAST(2 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Tue P1 CSE Sem 1 Sec A'),
        (@ActiveYearId, @Sem1Id, 1, @SecBId, @Cs101Id, @Fac2Id, @Room202Id, @P2Id, CAST(2 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Tue P2 CSE Sem 1 Sec B'),
        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Cs191Id, @Fac3Id, @Lab1Id,    @P5Id, CAST(2 AS TINYINT), N'Lab',      N'C',   NULL,              N'Seeded Tue P5 CSE Sec A Lab Batch C'),

        (@ActiveYearId, @Sem1Id, 1, @SecBId, @Cs101Id, @Fac2Id, @Room202Id, @P1Id, CAST(3 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Wed P1 CSE Sem 1 Sec B'),
        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Cs101Id, @Fac1Id, @SemHallId, @P3Id, CAST(3 AS TINYINT), N'Elective', N'ALL', N'OE-SEM1-COMP',   N'Seeded Wed P3 Open Elective Cohort'),

        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Ma101Id, @Fac2Id, @Room201Id, @P2Id, CAST(4 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Thu P2 CSE Sem 1 Sec A'),
        (@ActiveYearId, @Sem1Id, 1, @SecBId, @Cs191Id, @Fac3Id, @Lab1Id,    @P4Id, CAST(4 AS TINYINT), N'Lab',      N'B',   NULL,              N'Seeded Thu P4 CSE Sec B Lab Batch B'),

        (@ActiveYearId, @Sem1Id, 1, @SecAId, @Cs101Id, @Fac1Id, @Room201Id, @P1Id, CAST(5 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Fri P1 CSE Sem 1 Sec A'),
        (@ActiveYearId, @Sem1Id, 1, @SecBId, @Cs101Id, @Fac2Id, @Room202Id, @P3Id, CAST(5 AS TINYINT), N'Theory',   N'ALL', NULL,              N'Seeded Fri P3 CSE Sem 1 Sec B')
    ) AS src ([AcademicYearId], [SemesterId], [SemesterNumber], [SectionId], [CourseId], [FacultyId], [RoomId], [PeriodSlotId], [DayOfWeek], [SessionType], [LabBatchCode], [ElectiveGroupCode], [Remarks])
    ON target.[AcademicYearId] = src.[AcademicYearId]
       AND target.[SemesterNumber] = src.[SemesterNumber]
       AND target.[SectionId] = src.[SectionId]
       AND target.[DayOfWeek] = src.[DayOfWeek]
       AND target.[PeriodSlotId] = src.[PeriodSlotId]
       AND target.[LabBatchCode] = src.[LabBatchCode]
    WHEN NOT MATCHED THEN
        INSERT ([AcademicYearId], [SemesterId], [SemesterNumber], [SectionId], [CourseId], [FacultyId], [RoomId], [PeriodSlotId], [DayOfWeek], [SessionType], [LabBatchCode], [ElectiveGroupCode], [Remarks], [IsActive])
        VALUES (src.[AcademicYearId], src.[SemesterId], src.[SemesterNumber], src.[SectionId], src.[CourseId], src.[FacultyId], src.[RoomId], src.[PeriodSlotId], src.[DayOfWeek], src.[SessionType], src.[LabBatchCode], src.[ElectiveGroupCode], src.[Remarks], 1);

    -- 4. Seed substitute arrangement linked to Prof. Debolina Sen's approved leave on Monday 2026-10-12.
    DECLARE @SubTargetEntryId BIGINT = (
        SELECT TOP (1) [TimetableEntryId]
        FROM [tt].[TimetableEntries]
        WHERE [AcademicYearId] = @ActiveYearId
          AND [SemesterNumber] = 1
          AND [SectionId] = @SecBId
          AND [DayOfWeek] = 1
          AND [PeriodSlotId] = @P2Id
          AND [FacultyId] = @Fac2Id
          AND [IsActive] = 1
    );

    DECLARE @ApprovedLeaveId BIGINT = (
        SELECT TOP (1) [LeaveRequestId]
        FROM [fac].[FacultyLeaveRequests]
        WHERE [FacultyId] = @Fac2Id
          AND [Status] = N'Approved'
          AND [FromDate] <= CAST('2026-10-12' AS DATE)
          AND [ToDate] >= CAST('2026-10-12' AS DATE)
        ORDER BY [LeaveRequestId] DESC
    );

    IF @SubTargetEntryId IS NOT NULL AND @ApprovedLeaveId IS NOT NULL
    BEGIN
        MERGE INTO [tt].[TimetableSubstitutes] AS target
        USING (
            SELECT
                @SubTargetEntryId AS [TimetableEntryId],
                @ApprovedLeaveId AS [LeaveRequestId],
                CAST('2026-10-12' AS DATE) AS [SubstitutionDate],
                @Fac2Id AS [OriginalFacultyId],
                @Fac1Id AS [SubstituteFacultyId],
                N'Assigned' AS [Status],
                N'Dr. Arindam Chatterjee covering CS101 Sec B during Prof. Debolina Sen approved CL.' AS [Remarks]
        ) AS src
        ON target.[TimetableEntryId] = src.[TimetableEntryId]
           AND target.[SubstitutionDate] = src.[SubstitutionDate]
           AND target.[Status] <> N'Cancelled'
        WHEN NOT MATCHED THEN
            INSERT ([TimetableEntryId], [LeaveRequestId], [SubstitutionDate], [OriginalFacultyId], [SubstituteFacultyId], [Status], [Remarks])
            VALUES (src.[TimetableEntryId], src.[LeaveRequestId], src.[SubstitutionDate], src.[OriginalFacultyId], src.[SubstituteFacultyId], src.[Status], src.[Remarks]);
    END
END

PRINT N'[06_Timetable_Seed] Idempotent Indian Timetable baseline applied.';
GO
