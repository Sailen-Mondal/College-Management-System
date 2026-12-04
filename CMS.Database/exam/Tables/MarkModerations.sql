-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores immutable audit log of mark moderation and revaluation revisions (FR-EXM-05).

CREATE TABLE [exam].[MarkModerations]
(
    [ModerationId]     BIGINT        IDENTITY(1, 1) NOT NULL,
    [MarkId]           BIGINT        NOT NULL,
    [PreviousMarks]    DECIMAL(6, 2) NOT NULL,
    [RevisedMarks]     DECIMAL(6, 2) NOT NULL,
    [ModerationType]   NVARCHAR(24)  NOT NULL,
    [Reason]           NVARCHAR(300) NOT NULL,
    [ApprovedByUserId] BIGINT        NOT NULL,
    [CreatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_exam_Moderations_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_exam_MarkModerations] PRIMARY KEY CLUSTERED ([ModerationId] ASC),
    CONSTRAINT [FK_exam_Moderations_Mark] FOREIGN KEY ([MarkId]) REFERENCES [exam].[ExamMarks] ([MarkId]),
    CONSTRAINT [CK_exam_Moderations_Type] CHECK ([ModerationType] IN (N'Moderation', N'Revaluation', N'Grace'))
);
GO
