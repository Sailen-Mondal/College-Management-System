-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists scheduled exam date sheets with course, room, and invigilator names (FR-EXM-02).

CREATE PROCEDURE [exam].[usp_EXM_DateSheet_List]
    @ExamCycleId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ds.[DateSheetId],
        ds.[ExamCycleId],
        ec.[CycleCode],
        ds.[ExamTypeId],
        et.[TypeCode],
        et.[TypeName],
        ds.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        c.[Credits],
        ds.[ExamDate],
        ds.[SessionSlot],
        ds.[RoomId],
        rm.[RoomCode],
        ds.[InvigilatorFacultyId],
        f.[FullName] AS [InvigilatorName]
    FROM [exam].[ExamDateSheets] AS ds
    INNER JOIN [exam].[ExamCycles] AS ec ON ec.[ExamCycleId] = ds.[ExamCycleId]
    INNER JOIN [exam].[ExamTypes] AS et ON et.[ExamTypeId] = ds.[ExamTypeId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = ds.[CourseId]
    INNER JOIN [tt].[Rooms] AS rm ON rm.[RoomId] = ds.[RoomId]
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = ds.[InvigilatorFacultyId]
    WHERE (@ExamCycleId IS NULL OR ds.[ExamCycleId] = @ExamCycleId)
    ORDER BY ds.[ExamDate] ASC, ds.[SessionSlot] ASC, c.[CourseCode] ASC;
END;
GO
