-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores evaluated Hall Ticket and 3-tier attendance/fee eligibility state (FR-EXM-03).

CREATE PROCEDURE [exam].[usp_EXM_HallTicket_Upsert]
    @ExamCycleId         BIGINT,
    @StudentId           BIGINT,
    @EnrolmentNo         NVARCHAR(32),
    @StudentName         NVARCHAR(150),
    @AttendancePercent   DECIMAL(5, 2),
    @AttendanceStatus    NVARCHAR(32),
    @IsFeeCleared        BIT,
    @IsPrincipalOverride BIT           = 0,
    @OverrideReason      NVARCHAR(250) = NULL,
    @EligibilityStatus   NVARCHAR(32)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @HtNo NVARCHAR(40) = N'HT-' + CAST(@ExamCycleId AS NVARCHAR(8)) + N'-' + @EnrolmentNo;

    MERGE INTO [exam].[HallTickets] AS target
    USING (SELECT @ExamCycleId AS [ExamCycleId], @StudentId AS [StudentId]) AS src
    ON target.[ExamCycleId] = src.[ExamCycleId] AND target.[StudentId] = src.[StudentId]
    WHEN MATCHED THEN
        UPDATE SET
            [AttendancePercent]   = @AttendancePercent,
            [AttendanceStatus]    = @AttendanceStatus,
            [IsFeeCleared]        = @IsFeeCleared,
            [IsPrincipalOverride] = @IsPrincipalOverride,
            [OverrideReason]      = @OverrideReason,
            [EligibilityStatus]   = @EligibilityStatus,
            [IssuedAtUtc]         = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN
        INSERT ([ExamCycleId], [StudentId], [EnrolmentNo], [StudentName], [HallTicketNo], [AttendancePercent], [AttendanceStatus], [IsFeeCleared], [IsPrincipalOverride], [OverrideReason], [EligibilityStatus])
        VALUES (@ExamCycleId, @StudentId, @EnrolmentNo, @StudentName, @HtNo, @AttendancePercent, @AttendanceStatus, @IsFeeCleared, @IsPrincipalOverride, @OverrideReason, @EligibilityStatus);

    SELECT TOP (1) [HallTicketId], [HallTicketNo]
    FROM [exam].[HallTickets]
    WHERE [ExamCycleId] = @ExamCycleId AND [StudentId] = @StudentId;
END;
GO
