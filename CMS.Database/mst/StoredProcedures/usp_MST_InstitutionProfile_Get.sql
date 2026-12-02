-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Retrieves the primary institution profile record (FR-MST-04).

CREATE PROCEDURE [mst].[usp_MST_InstitutionProfile_Get]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        [InstitutionId],
        [InstitutionCode],
        [InstitutionName],
        [ShortName],
        [AffiliationNo],
        [AicteCode],
        [WebsiteUrl],
        [Email],
        [Phone],
        [AddressLine1],
        [City],
        [State],
        [PinCode],
        [LogoRelativePath],
        [DefaultCurrency],
        [DateDisplayFormat],
        [UpdatedAtUtc],
        [UpdatedByUserId]
    FROM [mst].[InstitutionProfile]
    ORDER BY [InstitutionId] ASC;
END;
GO
