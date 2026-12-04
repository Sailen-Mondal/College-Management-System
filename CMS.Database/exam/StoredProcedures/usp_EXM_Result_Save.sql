-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Saves computed course grades and semester SGPA/CGPA results, and lists/publishes results (FR-EXM-06..08).

CREATE PROCEDURE [exam].[usp_EXM_Result_Save]
    @ExamCycleId            BIGINT,
    @AcademicYearId         BIGINT,
    @SemesterNumber         INT,
    @StudentId              BIGINT,
    @EnrolmentNo            NVARCHAR(32),
    @StudentName            NVARCHAR(150),
    @TotalCreditsRegistered DECIMAL(6, 1),
    @TotalCreditsEarned     DECIMAL(6, 1),
    @Sgpa                   DECIMAL(4, 2),
    @Cgpa                   DECIMAL(4, 2),
    @BacklogCount           INT,
    @ResultStatus           NVARCHAR(24),
    @CourseId               BIGINT,
    @CourseCode             NVARCHAR(24),
    @CourseTitle            NVARCHAR(150),
    @Credits                DECIMAL(4, 1),
    @TotalWeightedMarks     DECIMAL(6, 2),
    @GradeLetter            NVARCHAR(8),
    @GradePoint             DECIMAL(4, 2),
    @IsPass                 BIT,
    @IsBacklog              BIT,
    @IsUfmHold              BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE INTO [exam].[StudentCourseResults] AS target
    USING (SELECT @ExamCycleId AS [ExamCycleId], @StudentId AS [StudentId], @CourseId AS [CourseId]) AS src
    ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[StudentId] = src.[StudentId] AND target.[CourseId] = src.[CourseId]
    WHEN MATCHED THEN
        UPDATE SET [TotalWeightedMarks] = @TotalWeightedMarks, [GradeLetter] = @GradeLetter, [GradePoint] = @GradePoint, [IsPass] = @IsPass, [IsBacklog] = @IsBacklog, [IsUfmHold] = @IsUfmHold
    WHEN NOT MATCHED THEN
        INSERT ([ExamCycleId], [StudentId], [CourseId], [CourseCode], [CourseTitle], [Credits], [TotalWeightedMarks], [GradeLetter], [GradePoint], [IsPass], [IsBacklog], [IsUfmHold])
        VALUES (@ExamCycleId, @StudentId, @CourseId, @CourseCode, @CourseTitle, @Credits, @TotalWeightedMarks, @GradeLetter, @GradePoint, @IsPass, @IsBacklog, @IsUfmHold);

    MERGE INTO [exam].[StudentSemesterResults] AS target
    USING (SELECT @ExamCycleId AS [ExamCycleId], @StudentId AS [StudentId]) AS src
    ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[StudentId] = src.[StudentId]
    WHEN MATCHED THEN
        UPDATE SET [TotalCreditsRegistered] = @TotalCreditsRegistered, [TotalCreditsEarned] = @TotalCreditsEarned, [Sgpa] = @Sgpa, [Cgpa] = @Cgpa, [BacklogCount] = @BacklogCount, [ResultStatus] = @ResultStatus
    WHEN NOT MATCHED THEN
        INSERT ([ExamCycleId], [AcademicYearId], [SemesterNumber], [StudentId], [EnrolmentNo], [StudentName], [TotalCreditsRegistered], [TotalCreditsEarned], [Sgpa], [Cgpa], [BacklogCount], [ResultStatus], [IsPublished])
        VALUES (@ExamCycleId, @AcademicYearId, @SemesterNumber, @StudentId, @EnrolmentNo, @StudentName, @TotalCreditsRegistered, @TotalCreditsEarned, @Sgpa, @Cgpa, @BacklogCount, @ResultStatus, 0);

    SELECT 1 AS [Saved];
END;
GO
