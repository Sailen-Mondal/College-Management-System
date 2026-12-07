-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists and submits/reviews fee concessions and scholarship waivers (FR-FEE-03).

CREATE PROCEDURE [fee].[usp_FEE_Concession_List]
    @StudentId BIGINT       = NULL,
    @Status    NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.[ConcessionId],
        c.[DemandId],
        d.[DemandNo],
        c.[StudentId],
        d.[EnrolmentNo],
        d.[StudentName],
        c.[ConcessionType],
        c.[AmountInr],
        c.[Reason],
        c.[Status],
        c.[ReviewedByUserId],
        c.[ReviewedAtUtc],
        c.[CreatedAtUtc]
    FROM [fee].[FeeConcessions] AS c
    INNER JOIN [fee].[StudentFeeDemands] AS d ON d.[DemandId] = c.[DemandId]
    WHERE (@StudentId IS NULL OR c.[StudentId] = @StudentId)
      AND (@Status IS NULL OR c.[Status] = @Status)
    ORDER BY c.[CreatedAtUtc] DESC;
END;
GO
