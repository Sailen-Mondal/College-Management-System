-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists assessed overdue and lost-book Library fines in INR with Fee sync readiness (FR-LIB-03).

CREATE PROCEDURE [lib].[usp_LIB_Fine_List]
    @MemberId   BIGINT       = NULL,
    @StudentId  BIGINT       = NULL,
    @FineStatus NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        f.[FineId],
        f.[LoanId],
        l.[CopyId],
        bc.[Barcode],
        b.[Title] AS [BookTitle],
        f.[MemberId],
        m.[MemberCode],
        m.[StudentId],
        m.[FullName] AS [MemberName],
        f.[FineType],
        f.[FineAmountInr],
        f.[FineStatus],
        f.[FeeDemandId],
        f.[FeeSyncStatus],
        f.[WaivedByUserId],
        f.[WaiveReason],
        f.[PaidAtUtc],
        f.[CreatedAtUtc]
    FROM [lib].[LibraryFines] AS f
    INNER JOIN [lib].[BookLoans] AS l ON l.[LoanId] = f.[LoanId]
    INNER JOIN [lib].[BookCopies] AS bc ON bc.[CopyId] = l.[CopyId]
    INNER JOIN [lib].[Books] AS b ON b.[BookId] = l.[BookId]
    INNER JOIN [lib].[LibraryMembers] AS m ON m.[MemberId] = f.[MemberId]
    WHERE (@MemberId IS NULL OR f.[MemberId] = @MemberId)
      AND (@StudentId IS NULL OR m.[StudentId] = @StudentId)
      AND (@FineStatus IS NULL OR f.[FineStatus] = @FineStatus)
    ORDER BY
        CASE WHEN f.[FineStatus] = N'Pending' THEN 0 ELSE 1 END ASC,
        f.[CreatedAtUtc] DESC,
        f.[FineId] DESC;
END;
GO
