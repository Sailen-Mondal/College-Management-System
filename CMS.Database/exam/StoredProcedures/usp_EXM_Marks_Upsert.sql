-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Upserts student assessment marks validating max marks and preventing edits after lock (FR-EXM-04).

CREATE PROCEDURE [exam].[usp_EXM_Marks_Upsert]
    @ExamCycleId          BIGINT,
    @ExamTypeId           BIGINT,
    @CourseId             BIGINT,
    @StudentId            BIGINT,
    @EnrolmentNo          NVARCHAR(32),
    @StudentName          NVARCHAR(150),
    @MarksObtained        DECIMAL(6, 2),
    @IsAbsent             BIT    = 0,
    @IsUfmHold            BIT    = 0,
    @SubmittedByFacultyId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @MaxMarks DECIMAL(6, 2) = ISNULL((SELECT [MaxMarks] FROM [exam].[ExamTypes] WHERE [ExamTypeId] = @ExamTypeId), 100.00);
    IF @MarksObtained < 0 OR @MarksObtained > @MaxMarks
    BEGIN
        SELECT -2 AS [ResultCode], N'Marks obtained exceed maximum marks for this exam type.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [MarkId];
        RETURN;
    END

    DECLARE @ExistingId BIGINT;
    DECLARE @IsLocked BIT = 0;

    BEGIN TRAN;

    SELECT TOP (1)
        @ExistingId = [MarkId],
        @IsLocked   = [IsLocked]
    FROM [exam].[ExamMarks] WITH (UPDLOCK, HOLDLOCK)
    WHERE [ExamCycleId] = @ExamCycleId AND [ExamTypeId] = @ExamTypeId AND [CourseId] = @CourseId AND [StudentId] = @StudentId;

    IF @ExistingId IS NOT NULL AND @IsLocked = 1
    BEGIN
        ROLLBACK TRAN;
        SELECT -3 AS [ResultCode], N'Marks are locked; use Moderation / Revaluation workflow to revise.' AS [ResultMessage], @ExistingId AS [MarkId];
        RETURN;
    END

    IF @ExistingId IS NOT NULL
    BEGIN
        UPDATE [exam].[ExamMarks]
        SET
            [MaxMarks]             = @MaxMarks,
            [MarksObtained]        = CASE WHEN @IsAbsent = 1 THEN 0.00 ELSE @MarksObtained END,
            [IsAbsent]             = @IsAbsent,
            [IsUfmHold]            = @IsUfmHold,
            [SubmittedByFacultyId] = @SubmittedByFacultyId,
            [UpdatedAtUtc]         = SYSUTCDATETIME()
        WHERE [MarkId] = @ExistingId;
    END
    ELSE
    BEGIN
        INSERT INTO [exam].[ExamMarks]
        ([ExamCycleId], [ExamTypeId], [CourseId], [StudentId], [EnrolmentNo], [StudentName], [MaxMarks], [MarksObtained], [IsAbsent], [IsUfmHold], [IsLocked], [SubmittedByFacultyId])
        VALUES
        (@ExamCycleId, @ExamTypeId, @CourseId, @StudentId, @EnrolmentNo, @StudentName, @MaxMarks, CASE WHEN @IsAbsent = 1 THEN 0.00 ELSE @MarksObtained END, @IsAbsent, @IsUfmHold, 0, @SubmittedByFacultyId);
        SET @ExistingId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END

    COMMIT TRAN;

    SELECT 0 AS [ResultCode], N'Marks saved.' AS [ResultMessage], @ExistingId AS [MarkId];
END;
GO
