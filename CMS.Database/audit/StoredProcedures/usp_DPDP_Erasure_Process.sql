-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Executes Two-Tier DPDP PII Erasure scrubbing SIS & AuditLog PII while preserving statutory financial ledgers (NFR-05).

CREATE PROCEDURE [audit].[usp_DPDP_Erasure_Process]
    @StudentId         BIGINT,
    @Reason            NVARCHAR(300),
    @ProcessedByUserId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Enrol NVARCHAR(32) = (SELECT TOP (1) [EnrolmentNo] FROM [sis].[Students] WHERE [StudentId] = @StudentId);
    IF @Enrol IS NULL
    BEGIN
        SELECT CAST(0 AS BIGINT) AS [ErasureRequestId];
        RETURN;
    END

    BEGIN TRAN;

    INSERT INTO [audit].[DpdpErasureRequests]
    ([StudentId], [EnrolmentNo], [Reason], [Status], [ProcessedByUserId], [ProcessedAtUtc])
    VALUES
    (@StudentId, @Enrol, @Reason, N'Completed', @ProcessedByUserId, SYSUTCDATETIME());

    DECLARE @ReqId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    UPDATE [sis].[Students]
    SET
        [FullName]       = N'REDACTED-' + CAST(@StudentId AS NVARCHAR(12)),
        [Email]          = N'redacted-' + CAST(@StudentId AS NVARCHAR(12)) + N'@dpdp.local',
        [Mobile]         = N'0000000000',
        [GuardianName]   = NULL,
        [GuardianMobile] = NULL,
        [MaskedAadhaar]  = NULL,
        [AadhaarHashHex] = NULL,
        [AddressLine]    = NULL,
        [City]           = NULL,
        [State]          = NULL,
        [UpdatedAtUtc]   = SYSUTCDATETIME()
    WHERE [StudentId] = @StudentId;

    UPDATE [audit].[AuditLog]
    SET
        [OldValuesJson] = NULL,
        [NewValuesJson] = N'{"dpdpScrubbed":true}',
        [IsPiiScrubbed] = 1
    WHERE [EntityName] = N'sis.Students'
      AND [EntityId] = CAST(@StudentId AS NVARCHAR(64))
      AND [IsPiiScrubbed] = 0;

    COMMIT TRAN;

    SELECT @ReqId AS [ErasureRequestId];
END;
GO
