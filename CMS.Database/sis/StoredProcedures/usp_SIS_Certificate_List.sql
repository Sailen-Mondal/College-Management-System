-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists and issues official student certificates (IDCard, Bonafide, Transfer, Character) and parent-ward mappings (FR-STU-05, FR-POR-03).

CREATE PROCEDURE [sis].[usp_SIS_Certificate_List]
    @StudentId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.[CertificateId],
        c.[StudentId],
        s.[EnrolmentNo],
        s.[FullName] AS [StudentName],
        c.[CertificateType],
        c.[CertificateNo],
        c.[Purpose],
        c.[Status],
        c.[IssuedByUserId],
        c.[IssuedAtUtc]
    FROM [sis].[CertificateRequests] AS c
    INNER JOIN [sis].[Students] AS s ON s.[StudentId] = c.[StudentId]
    WHERE (@StudentId IS NULL OR c.[StudentId] = @StudentId)
    ORDER BY c.[IssuedAtUtc] DESC, c.[CertificateId] DESC;
END;
GO
