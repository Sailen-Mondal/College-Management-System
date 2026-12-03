-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists Hall Tickets and 3-tier eligibility evaluation records (FR-EXM-03).

CREATE PROCEDURE [exam].[usp_EXM_HallTicket_List]
    @ExamCycleId BIGINT = NULL,
    @StudentId   BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ht.[HallTicketId],
        ht.[ExamCycleId],
        ec.[CycleCode],
        ec.[CycleName],
        ht.[StudentId],
        ht.[EnrolmentNo],
        ht.[StudentName],
        ht.[HallTicketNo],
        ht.[AttendancePercent],
        ht.[AttendanceStatus],
        ht.[IsFeeCleared],
        ht.[IsPrincipalOverride],
        ht.[OverrideReason],
        ht.[EligibilityStatus],
        ht.[IssuedAtUtc]
    FROM [exam].[HallTickets] AS ht
    INNER JOIN [exam].[ExamCycles] AS ec ON ec.[ExamCycleId] = ht.[ExamCycleId]
    WHERE (@ExamCycleId IS NULL OR ht.[ExamCycleId] = @ExamCycleId)
      AND (@StudentId IS NULL OR ht.[StudentId] = @StudentId)
    ORDER BY ht.[EnrolmentNo] ASC;
END;
GO
