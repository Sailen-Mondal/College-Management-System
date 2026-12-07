-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates an Exam Date Sheet slot enforcing room and invigilator clash checks (FR-EXM-02).

CREATE PROCEDURE [exam].[usp_EXM_DateSheet_Upsert]
    @DateSheetId          BIGINT      = NULL,
    @ExamCycleId          BIGINT,
    @ExamTypeId           BIGINT,
    @CourseId             BIGINT,
    @ExamDate             DATE,
    @SessionSlot          NVARCHAR(8),
    @RoomId               BIGINT,
    @InvigilatorFacultyId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF EXISTS
    (
        SELECT 1
        FROM [exam].[ExamDateSheets] WITH (UPDLOCK, HOLDLOCK)
        WHERE [ExamDate] = @ExamDate
          AND [SessionSlot] = @SessionSlot
          AND ([RoomId] = @RoomId OR [InvigilatorFacultyId] = @InvigilatorFacultyId)
          AND (@DateSheetId IS NULL OR [DateSheetId] <> @DateSheetId)
          AND NOT ([ExamCycleId] = @ExamCycleId AND [ExamTypeId] = @ExamTypeId AND [CourseId] = @CourseId)
    )
    BEGIN
        ROLLBACK TRAN;
        SELECT -2 AS [ResultCode], N'Exam room or invigilator is already booked for this date and session.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [DateSheetId];
        RETURN;
    END

    MERGE INTO [exam].[ExamDateSheets] AS target
    USING (SELECT @ExamCycleId AS [ExamCycleId], @ExamTypeId AS [ExamTypeId], @CourseId AS [CourseId]) AS src
    ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[ExamTypeId] = src.[ExamTypeId] AND target.[CourseId] = src.[CourseId]
    WHEN MATCHED THEN
        UPDATE SET [ExamDate] = @ExamDate, [SessionSlot] = @SessionSlot, [RoomId] = @RoomId, [InvigilatorFacultyId] = @InvigilatorFacultyId
    WHEN NOT MATCHED THEN
        INSERT ([ExamCycleId], [ExamTypeId], [CourseId], [ExamDate], [SessionSlot], [RoomId], [InvigilatorFacultyId])
        VALUES (@ExamCycleId, @ExamTypeId, @CourseId, @ExamDate, @SessionSlot, @RoomId, @InvigilatorFacultyId);

    DECLARE @Id BIGINT = (SELECT TOP (1) [DateSheetId] FROM [exam].[ExamDateSheets] WHERE [ExamCycleId] = @ExamCycleId AND [ExamTypeId] = @ExamTypeId AND [CourseId] = @CourseId);

    COMMIT TRAN;

    SELECT 0 AS [ResultCode], N'Exam date sheet saved.' AS [ResultMessage], @Id AS [DateSheetId];
END;
GO
