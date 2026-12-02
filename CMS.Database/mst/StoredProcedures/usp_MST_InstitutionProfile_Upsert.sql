-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates the institution profile configuration (FR-MST-04).

CREATE PROCEDURE [mst].[usp_MST_InstitutionProfile_Upsert]
    @InstitutionCode   NVARCHAR(32),
    @InstitutionName   NVARCHAR(200),
    @ShortName         NVARCHAR(64)  = NULL,
    @AffiliationNo     NVARCHAR(64)  = NULL,
    @AicteCode         NVARCHAR(64)  = NULL,
    @WebsiteUrl        NVARCHAR(256) = NULL,
    @Email             NVARCHAR(256) = NULL,
    @Phone             NVARCHAR(32)  = NULL,
    @AddressLine1      NVARCHAR(256) = NULL,
    @City              NVARCHAR(100) = NULL,
    @State             NVARCHAR(100) = NULL,
    @PinCode           NVARCHAR(16)  = NULL,
    @LogoRelativePath  NVARCHAR(260) = NULL,
    @DefaultCurrency   NVARCHAR(8)   = N'INR',
    @DateDisplayFormat NVARCHAR(32)  = N'dd-MMM-yyyy',
    @UpdatedByUserId   BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ExistingId BIGINT;
    SELECT TOP (1) @ExistingId = [InstitutionId]
    FROM [mst].[InstitutionProfile]
    ORDER BY [InstitutionId] ASC;

    IF @ExistingId IS NULL
    BEGIN
        INSERT INTO [mst].[InstitutionProfile]
        (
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
        )
        VALUES
        (
            @InstitutionCode,
            @InstitutionName,
            @ShortName,
            @AffiliationNo,
            @AicteCode,
            @WebsiteUrl,
            @Email,
            @Phone,
            @AddressLine1,
            @City,
            @State,
            @PinCode,
            @LogoRelativePath,
            ISNULL(@DefaultCurrency, N'INR'),
            ISNULL(@DateDisplayFormat, N'dd-MMM-yyyy'),
            SYSUTCDATETIME(),
            @UpdatedByUserId
        );

        SET @ExistingId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[InstitutionProfile]
        SET
            [InstitutionCode]   = @InstitutionCode,
            [InstitutionName]   = @InstitutionName,
            [ShortName]         = @ShortName,
            [AffiliationNo]     = @AffiliationNo,
            [AicteCode]         = @AicteCode,
            [WebsiteUrl]        = @WebsiteUrl,
            [Email]             = @Email,
            [Phone]             = @Phone,
            [AddressLine1]      = @AddressLine1,
            [City]              = @City,
            [State]             = @State,
            [PinCode]           = @PinCode,
            [LogoRelativePath]  = ISNULL(@LogoRelativePath, [LogoRelativePath]),
            [DefaultCurrency]   = ISNULL(@DefaultCurrency, N'INR'),
            [DateDisplayFormat] = ISNULL(@DateDisplayFormat, N'dd-MMM-yyyy'),
            [UpdatedAtUtc]      = SYSUTCDATETIME(),
            [UpdatedByUserId]   = @UpdatedByUserId
        WHERE [InstitutionId] = @ExistingId;
    END

    SELECT @ExistingId AS [InstitutionId];
END;
GO
