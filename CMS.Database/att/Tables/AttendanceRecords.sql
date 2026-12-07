-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Per-student Present/Absent/Leave/OD attendance rows for each captured period session (FR-ATT-01).

CREATE TABLE [att].[AttendanceRecords]
(
    [AttendanceRecordId] BIGINT        IDENTITY(1, 1) NOT NULL,
    [SessionId]          BIGINT        NOT NULL,
    [StudentId]          BIGINT        NOT NULL,
    [EnrolmentNo]        NVARCHAR(32)  NOT NULL,
    [StudentName]        NVARCHAR(150) NOT NULL,
    [Status]             NCHAR(1)      NOT NULL,
    [Remarks]            NVARCHAR(200) NULL,
    [UpdatedAtUtc]       DATETIME2(3)  NOT NULL CONSTRAINT [DF_att_AttendanceRecords_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_att_AttendanceRecords] PRIMARY KEY CLUSTERED ([AttendanceRecordId] ASC),
    CONSTRAINT [FK_att_AttendanceRecords_Session] FOREIGN KEY ([SessionId]) REFERENCES [att].[AttendanceSessions] ([SessionId]),
    CONSTRAINT [UQ_att_AttendanceRecords_SessionStudent] UNIQUE NONCLUSTERED ([SessionId] ASC, [StudentId] ASC),
    CONSTRAINT [CK_att_AttendanceRecords_Status] CHECK ([Status] IN (N'P', N'A', N'L', N'O'))
);
GO

CREATE NONCLUSTERED INDEX [IX_att_AttendanceRecords_Student]
    ON [att].[AttendanceRecords] ([StudentId] ASC, [SessionId] ASC)
    INCLUDE ([Status]);
GO
