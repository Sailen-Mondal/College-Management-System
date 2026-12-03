-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores generated Hall Tickets and 3-tier eligibility evaluation (attendance, fee dues, override) (FR-EXM-03).

CREATE TABLE [exam].[HallTickets]
(
    [HallTicketId]        BIGINT        IDENTITY(1, 1) NOT NULL,
    [ExamCycleId]         BIGINT        NOT NULL,
    [StudentId]           BIGINT        NOT NULL,
    [EnrolmentNo]         NVARCHAR(32)  NOT NULL,
    [StudentName]         NVARCHAR(150) NOT NULL,
    [HallTicketNo]        NVARCHAR(40)  NOT NULL,
    [AttendancePercent]   DECIMAL(5, 2) NOT NULL,
    [AttendanceStatus]    NVARCHAR(32)  NOT NULL,
    [IsFeeCleared]        BIT           NOT NULL,
    [IsPrincipalOverride] BIT           NOT NULL CONSTRAINT [DF_exam_HallTickets_Override] DEFAULT (0),
    [OverrideReason]      NVARCHAR(250) NULL,
    [EligibilityStatus]   NVARCHAR(32)  NOT NULL,
    [IssuedAtUtc]         DATETIME2(3)  NOT NULL CONSTRAINT [DF_exam_HallTickets_IssuedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_exam_HallTickets] PRIMARY KEY CLUSTERED ([HallTicketId] ASC),
    CONSTRAINT [UQ_exam_HallTickets_CycleStudent] UNIQUE ([ExamCycleId], [StudentId]),
    CONSTRAINT [FK_exam_HallTickets_Cycle] FOREIGN KEY ([ExamCycleId]) REFERENCES [exam].[ExamCycles] ([ExamCycleId]),
    CONSTRAINT [FK_exam_HallTickets_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId]),
    CONSTRAINT [CK_exam_HallTickets_Status] CHECK ([EligibilityStatus] IN (N'Issued', N'BlockedAttendance', N'BlockedFees', N'BlockedBoth'))
);
GO
