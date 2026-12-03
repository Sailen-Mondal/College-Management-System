-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Approves or rejects a pending attendance condonation request with reviewer metadata (FR-ATT-05).

CREATE PROCEDURE [att].[usp_ATT_Condonation_Review]
    @CondonationRequestId BIGINT,
    @Status               NVARCHAR(24),
    @ReviewedByUserId     BIGINT,
    @ReviewerRemarks      NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE [att].[CondonationRequests]
    SET
        [Status]           = @Status,
        [ReviewedByUserId] = @ReviewedByUserId,
        [ReviewerRemarks]  = @ReviewerRemarks,
        [ReviewedAtUtc]    = SYSUTCDATETIME()
    WHERE [CondonationRequestId] = @CondonationRequestId
      AND [Status] = N'Pending';

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
