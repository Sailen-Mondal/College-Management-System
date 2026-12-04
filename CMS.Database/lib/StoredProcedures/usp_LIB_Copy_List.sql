-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists barcoded physical book copies filtered by BookId, Barcode, or CopyStatus (FR-LIB-01).

CREATE PROCEDURE [lib].[usp_LIB_Copy_List]
    @BookId     BIGINT       = NULL,
    @Barcode    NVARCHAR(48) = NULL,
    @CopyStatus NVARCHAR(32) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        bc.[CopyId],
        bc.[BookId],
        b.[ISBN13],
        b.[Title] AS [BookTitle],
        b.[Authors],
        bc.[Barcode],
        bc.[AccessionNo],
        bc.[ConditionStatus],
        bc.[CopyStatus],
        bc.[AcquiredDate],
        bc.[UpdatedAtUtc]
    FROM [lib].[BookCopies] AS bc
    INNER JOIN [lib].[Books] AS b ON b.[BookId] = bc.[BookId]
    WHERE (@BookId IS NULL OR bc.[BookId] = @BookId)
      AND (@Barcode IS NULL OR bc.[Barcode] = @Barcode)
      AND (@CopyStatus IS NULL OR bc.[CopyStatus] = @CopyStatus)
    ORDER BY b.[Title] ASC, bc.[Barcode] ASC;
END;
GO
