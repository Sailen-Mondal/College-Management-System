-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Indian Attendance student rosters, sample period sessions, and condonation baselines (FR-ATT-01..06).

DECLARE @ActiveYearId BIGINT = (SELECT [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @BtechCseId BIGINT = (SELECT [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');
DECLARE @SecAId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'A');
DECLARE @SecBId BIGINT = (SELECT [SectionId] FROM [mst].[Sections] WHERE [ProgramId] = @BtechCseId AND [AcademicYearId] = @ActiveYearId AND [SemesterNumber] = 1 AND [SectionCode] = N'B');

IF @ActiveYearId IS NOT NULL AND @SecAId IS NOT NULL AND @SecBId IS NOT NULL
BEGIN
    MERGE INTO [att].[StudentRosters] AS target
    USING (VALUES
        (CAST(1001 AS BIGINT), N'VITM26CSE001', N'Rahul Sharma',    @SecAId, @ActiveYearId, N'A', N'rahul.sharma@vitmkolkata.edu.in',    N'+919830021001'),
        (CAST(1002 AS BIGINT), N'VITM26CSE002', N'Priya Banerjee',  @SecAId, @ActiveYearId, N'A', N'priya.banerjee@vitmkolkata.edu.in',  N'+919830021002'),
        (CAST(1003 AS BIGINT), N'VITM26CSE003', N'Amitava Roy',     @SecAId, @ActiveYearId, N'B', N'amitava.roy@vitmkolkata.edu.in',     N'+919830021003'),
        (CAST(1004 AS BIGINT), N'VITM26CSE004', N'Sneha Mukherjee', @SecAId, @ActiveYearId, N'B', N'sneha.mukherjee@vitmkolkata.edu.in', N'+919830021004'),
        (CAST(1005 AS BIGINT), N'VITM26CSE005', N'Anirban Ghosh',   @SecAId, @ActiveYearId, N'C', N'anirban.ghosh@vitmkolkata.edu.in',   N'+919830021005'),
        (CAST(1006 AS BIGINT), N'VITM26CSE006', N'Riya Chatterjee', @SecBId, @ActiveYearId, N'A', N'riya.chatterjee@vitmkolkata.edu.in', N'+919830021006'),
        (CAST(1007 AS BIGINT), N'VITM26CSE007', N'Sayan Dasgupta',  @SecBId, @ActiveYearId, N'B', N'sayan.dasgupta@vitmkolkata.edu.in',  N'+919830021007')
    ) AS src ([StudentId], [EnrolmentNo], [StudentName], [SectionId], [AcademicYearId], [LabBatchCode], [StudentEmail], [ParentMobile])
    ON target.[StudentId] = src.[StudentId] AND target.[SectionId] = src.[SectionId] AND target.[AcademicYearId] = src.[AcademicYearId]
    WHEN NOT MATCHED THEN
        INSERT ([StudentId], [EnrolmentNo], [StudentName], [SectionId], [AcademicYearId], [LabBatchCode], [StudentEmail], [ParentMobile], [IsActive])
        VALUES (src.[StudentId], src.[EnrolmentNo], src.[StudentName], src.[SectionId], src.[AcademicYearId], src.[LabBatchCode], src.[StudentEmail], src.[ParentMobile], 1);

    DECLARE @Cs101Id BIGINT = (SELECT [CourseId] FROM [mst].[Courses] WHERE [CourseCode] = N'CS101');
    DECLARE @Fac1Id BIGINT = (SELECT [FacultyId] FROM [fac].[FacultyProfiles] WHERE [EmployeeCode] = N'FAC-CSE-001');
    DECLARE @P1Id BIGINT = (SELECT [PeriodSlotId] FROM [tt].[PeriodSlots] WHERE [SlotCode] = N'P1' AND [AcademicYearId] IS NULL);

    DECLARE @EntrySecAMonP1 BIGINT = (
        SELECT TOP (1) [TimetableEntryId]
        FROM [tt].[TimetableEntries]
        WHERE [AcademicYearId] = @ActiveYearId
          AND [SectionId] = @SecAId
          AND [CourseId] = @Cs101Id
          AND [FacultyId] = @Fac1Id
          AND [PeriodSlotId] = @P1Id
          AND [DayOfWeek] = 1
          AND [IsActive] = 1
    );

    IF @EntrySecAMonP1 IS NOT NULL AND @Cs101Id IS NOT NULL AND @Fac1Id IS NOT NULL AND @P1Id IS NOT NULL
    BEGIN
        -- Seed 4 Monday CS101 sessions so Rahul=100%, Priya=75%, Amitava=75% (2P+1O), Sneha=50% (Detained), Anirban=75%.
        DECLARE @Dates TABLE ([SessionDate] DATE NOT NULL, [Seq] INT NOT NULL);
        INSERT INTO @Dates ([SessionDate], [Seq])
        VALUES ('2026-08-03', 1), ('2026-08-10', 2), ('2026-08-17', 3), ('2026-08-24', 4);

        DECLARE @CurrentDate DATE;
        DECLARE @Seq INT;

        DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
            SELECT [SessionDate], [Seq] FROM @Dates;
        OPEN cur;
        FETCH NEXT FROM cur INTO @CurrentDate, @Seq;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            DECLARE @SessId BIGINT = (
                SELECT [SessionId]
                FROM [att].[AttendanceSessions]
                WHERE [TimetableEntryId] = @EntrySecAMonP1 AND [AttendanceDate] = @CurrentDate
            );

            IF @SessId IS NULL
            BEGIN
                INSERT INTO [att].[AttendanceSessions]
                (
                    [TimetableEntryId], [AcademicYearId], [SemesterNumber], [SectionId],
                    [CourseId], [FacultyId], [PeriodSlotId], [AttendanceDate], [EditWindowExpiresAtUtc], [IsLocked]
                )
                VALUES
                (
                    @EntrySecAMonP1, @ActiveYearId, 1, @SecAId,
                    @Cs101Id, @Fac1Id, @P1Id, @CurrentDate, DATEADD(HOUR, 24, CAST(@CurrentDate AS DATETIME2(3))), 0
                );
                SET @SessId = CAST(SCOPE_IDENTITY() AS BIGINT);
            END

            MERGE INTO [att].[AttendanceRecords] AS target
            USING (VALUES
                (CAST(1001 AS BIGINT), N'VITM26CSE001', N'Rahul Sharma',    N'P'),
                (CAST(1002 AS BIGINT), N'VITM26CSE002', N'Priya Banerjee',  CASE WHEN @Seq = 4 THEN N'A' ELSE N'P' END),
                (CAST(1003 AS BIGINT), N'VITM26CSE003', N'Amitava Roy',     CASE WHEN @Seq = 2 THEN N'O' WHEN @Seq = 4 THEN N'A' ELSE N'P' END),
                (CAST(1004 AS BIGINT), N'VITM26CSE004', N'Sneha Mukherjee', CASE WHEN @Seq IN (1, 2) THEN N'P' ELSE N'A' END),
                (CAST(1005 AS BIGINT), N'VITM26CSE005', N'Anirban Ghosh',   CASE WHEN @Seq = 3 THEN N'A' ELSE N'P' END)
            ) AS src ([StudentId], [EnrolmentNo], [StudentName], [Status])
            ON target.[SessionId] = @SessId AND target.[StudentId] = src.[StudentId]
            WHEN NOT MATCHED THEN
                INSERT ([SessionId], [StudentId], [EnrolmentNo], [StudentName], [Status])
                VALUES (@SessId, src.[StudentId], src.[EnrolmentNo], src.[StudentName], src.[Status]);

            FETCH NEXT FROM cur INTO @CurrentDate, @Seq;
        END

        CLOSE cur;
        DEALLOCATE cur;

        -- Seed one sample condonation request for Sneha / Anirban review workflow.
        MERGE INTO [att].[CondonationRequests] AS target
        USING (SELECT @ActiveYearId AS [AcademicYearId], 1 AS [SemesterNumber], CAST(1004 AS BIGINT) AS [StudentId]) AS src
        ON target.[AcademicYearId] = src.[AcademicYearId]
           AND target.[SemesterNumber] = src.[SemesterNumber]
           AND target.[StudentId] = src.[StudentId]
        WHEN NOT MATCHED THEN
            INSERT ([AcademicYearId], [SemesterNumber], [StudentId], [EnrolmentNo], [StudentName], [CourseId], [CurrentPercent], [Reason], [Status])
            VALUES (@ActiveYearId, 1, 1004, N'VITM26CSE004', N'Sneha Mukherjee', @Cs101Id, 50.00, N'Medical recovery documentation submitted.', N'Pending');
    END
END

PRINT N'[07_Attendance_Seed] Idempotent Indian Attendance baseline applied.';
GO
