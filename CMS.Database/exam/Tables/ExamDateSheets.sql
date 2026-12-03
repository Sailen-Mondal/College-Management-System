-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores exam date sheets with room and invigilator clash-free scheduling (FR-EXM-02).

CREATE TABLE [exam].[ExamDateSheets]
(
    [DateSheetId]          BIGINT       IDENTITY(1, 1) NOT NULL,
    [ExamCycleId]          BIGINT       NOT NULL,
    [ExamTypeId]           BIGINT       NOT NULL,
    [CourseId]             BIGINT       NOT NULL,
    [ExamDate]             DATE         NOT NULL,
    [SessionSlot]          NVARCHAR(8)  NOT NULL,
    [RoomId]               BIGINT       NOT NULL,
    [InvigilatorFacultyId] BIGINT       NOT NULL,
    CONSTRAINT [PK_exam_ExamDateSheets] PRIMARY KEY CLUSTERED ([DateSheetId] ASC),
    CONSTRAINT [UQ_exam_DateSheet_Course] UNIQUE ([ExamCycleId], [ExamTypeId], [CourseId]),
    CONSTRAINT [FK_exam_DateSheet_Cycle] FOREIGN KEY ([ExamCycleId]) REFERENCES [exam].[ExamCycles] ([ExamCycleId]),
    CONSTRAINT [FK_exam_DateSheet_Type] FOREIGN KEY ([ExamTypeId]) REFERENCES [exam].[ExamTypes] ([ExamTypeId]),
    CONSTRAINT [FK_exam_DateSheet_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId]),
    CONSTRAINT [FK_exam_DateSheet_Room] FOREIGN KEY ([RoomId]) REFERENCES [tt].[Rooms] ([RoomId]),
    CONSTRAINT [FK_exam_DateSheet_Invigilator] FOREIGN KEY ([InvigilatorFacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [CK_exam_DateSheet_Slot] CHECK ([SessionSlot] IN (N'FN', N'AN'))
);
GO
