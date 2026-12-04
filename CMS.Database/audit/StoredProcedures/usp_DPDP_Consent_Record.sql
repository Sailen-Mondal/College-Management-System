-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Records a DPDP Act 2023 consent entry with age-18 self-consent tracking (NFR-05).

CREATE PROCEDURE [audit].[usp_DPDP_Consent_Record]
    @StudentId          BIGINT        = NULL,
    @SubjectName        NVARCHAR(150),
    @ConsentScope       NVARCHAR(64),
    @IsGranted          BIT,
    @IsAdultSelfConsent BIT           = 1,
    @GuardianName       NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [audit].[DpdpConsentRecords]
    ([StudentId], [SubjectName], [ConsentScope], [IsGranted], [IsAdultSelfConsent], [GuardianName])
    VALUES
    (@StudentId, @SubjectName, @ConsentScope, @IsGranted, @IsAdultSelfConsent, @GuardianName);

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [ConsentId];
END;
GO
