-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists per-student attendance markings for a given session ID (FR-ATT-01).

CREATE PROCEDURE [att].[usp_ATT_Session_ListRecords]
    @SessionId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [AttendanceRecordId],
        [SessionId],
        [StudentId],
        [EnrolmentNo],
        [StudentName],
        [Status],
        [Remarks],
        [UpdatedAtUtc]
    FROM [att].[AttendanceRecords]
    WHERE [SessionId] = @SessionId
    ORDER BY [EnrolmentNo] ASC;
END;
GO
