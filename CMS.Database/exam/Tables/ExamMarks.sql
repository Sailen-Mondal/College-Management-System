-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores faculty-submitted student assessment marks with lock and UFM hold controls (FR-EXM-04).

CREATE TABLE [exam].[ExamMarks]
(
    [MarkId]               BIGINT        IDENTITY(1, 1) NOT NULL,
    [ExamCycleId]          BIGINT        NOT NULL,
    [ExamTypeId]           BIGINT        NOT NULL,
    [CourseId]             BIGINT        NOT NULL,
    [StudentId]            BIGINT        NOT NULL,
    [EnrolmentNo]          NVARCHAR(32)  NOT NULL,
    [StudentName]          NVARCHAR(150) NOT NULL,
    [MaxMarks]             DECIMAL(6, 2) NOT NULL,
    [MarksObtained]        DECIMAL(6, 2) NOT NULL,
    [IsAbsent]             BIT           NOT NULL CONSTRAINT [DF_exam_Marks_Absent] DEFAULT (0),
    [IsUfmHold]            BIT           NOT NULL CONSTRAINT [DF_exam_Marks_Ufm] DEFAULT (0),
    [IsLocked]             BIT           NOT NULL CONSTRAINT [DF_exam_Marks_Locked] DEFAULT (0),
    [SubmittedByFacultyId] BIGINT        NULL,
    [UpdatedAtUtc]         DATETIME2(3)  NOT NULL CONSTRAINT [DF_exam_Marks_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_exam_ExamMarks] PRIMARY KEY CLUSTERED ([MarkId] ASC),
    CONSTRAINT [UQ_exam_ExamMarks_Key] UNIQUE ([ExamCycleId], [ExamTypeId], [CourseId], [StudentId]),
    CONSTRAINT [FK_exam_Marks_Cycle] FOREIGN KEY ([ExamCycleId]) REFERENCES [exam].[ExamCycles] ([ExamCycleId]),
    CONSTRAINT [FK_exam_Marks_Type] FOREIGN KEY ([ExamTypeId]) REFERENCES [exam].[ExamTypes] ([ExamTypeId]),
    CONSTRAINT [FK_exam_Marks_Course] FOREIGN KEY ([CourseId]) REFERENCES [mst].[Courses] ([CourseId]),
    CONSTRAINT [FK_exam_Marks_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId]),
    CONSTRAINT [CK_exam_Marks_Bounds] CHECK ([MarksObtained] >= 0 AND [MarksObtained] <= [MaxMarks])
);
GO
