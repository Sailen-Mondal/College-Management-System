-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Records issuance of a student certificate (IDCard, Bonafide, Transfer, Character) (FR-STU-05).

CREATE PROCEDURE [sis].[usp_SIS_Certificate_Issue]
    @StudentId       BIGINT,
    @CertificateType NVARCHAR(24),
    @Purpose         NVARCHAR(250) = NULL,
    @IssuedByUserId  BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CertNo NVARCHAR(40) = N'CERT-' + UPPER(LEFT(@CertificateType, 3)) + N'-' + RIGHT(N'000000' + CAST(@StudentId AS NVARCHAR(10)), 6) + N'-' + RIGHT(CAST(ABS(CHECKSUM(NEWID())) AS NVARCHAR(10)), 4);

    INSERT INTO [sis].[CertificateRequests]
    ([StudentId], [CertificateType], [CertificateNo], [Purpose], [Status], [IssuedByUserId])
    VALUES
    (@StudentId, @CertificateType, @CertNo, @Purpose, N'Issued', @IssuedByUserId);

    DECLARE @Id BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    SELECT @Id AS [CertificateId], @CertNo AS [CertificateNo];
END;
GO
