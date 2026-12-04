-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Records and lists India DPDP Act 2023 consent records (NFR-05).

CREATE PROCEDURE [audit].[usp_DPDP_Consent_List]
    @StudentId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [ConsentId],
        [StudentId],
        [SubjectName],
        [ConsentScope],
        [IsGranted],
        [IsAdultSelfConsent],
        [GuardianName],
        [RecordedAtUtc]
    FROM [audit].[DpdpConsentRecords]
    WHERE (@StudentId IS NULL OR [StudentId] = @StudentId)
    ORDER BY [RecordedAtUtc] DESC;
END;
GO
