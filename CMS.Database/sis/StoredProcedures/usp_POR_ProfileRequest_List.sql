-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists portal profile update requests filtered by student or status (FR-POR-04).

CREATE PROCEDURE [sis].[usp_POR_ProfileRequest_List]
    @StudentId BIGINT       = NULL,
    @Status    NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.[RequestId],
        r.[StudentId],
        s.[EnrolmentNo],
        s.[FullName] AS [StudentName],
        r.[RequestedByUserId],
        r.[RequestedMobile],
        r.[RequestedEmail],
        r.[RequestedAddress],
        r.[Reason],
        r.[Status],
        r.[ReviewedByUserId],
        r.[ReviewerRemarks],
        r.[ReviewedAtUtc],
        r.[CreatedAtUtc]
    FROM [sis].[ProfileUpdateRequests] AS r
    INNER JOIN [sis].[Students] AS s ON s.[StudentId] = r.[StudentId]
    WHERE (@StudentId IS NULL OR r.[StudentId] = @StudentId)
      AND (@Status IS NULL OR r.[Status] = @Status)
    ORDER BY
        CASE WHEN r.[Status] = N'Pending' THEN 0 ELSE 1 END ASC,
        r.[CreatedAtUtc] DESC;
END;
GO
