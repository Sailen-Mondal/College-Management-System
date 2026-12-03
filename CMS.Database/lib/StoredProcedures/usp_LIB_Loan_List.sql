-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists Library circulation loans with book, barcode, member, and overdue metadata (FR-LIB-02).

CREATE PROCEDURE [lib].[usp_LIB_Loan_List]
    @MemberId    BIGINT       = NULL,
    @StudentId   BIGINT       = NULL,
    @LoanStatus  NVARCHAR(24) = NULL,
    @OverdueOnly BIT          = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    SELECT
        l.[LoanId],
        l.[CopyId],
        bc.[Barcode],
        l.[BookId],
        b.[ISBN13],
        b.[Title] AS [BookTitle],
        l.[MemberId],
        m.[MemberCode],
        m.[MemberType],
        m.[StudentId],
        m.[FacultyId],
        m.[FullName] AS [MemberName],
        l.[IssuedAtUtc],
        l.[DueDateUtc],
        l.[ReturnedAtUtc],
        l.[RenewalCount],
        l.[LoanStatus],
        l.[Remarks],
        CAST(CASE WHEN l.[LoanStatus] = N'Active' AND l.[DueDateUtc] < @NowUtc THEN 1 ELSE 0 END AS BIT) AS [IsOverdue]
    FROM [lib].[BookLoans] AS l
    INNER JOIN [lib].[BookCopies] AS bc ON bc.[CopyId] = l.[CopyId]
    INNER JOIN [lib].[Books] AS b ON b.[BookId] = l.[BookId]
    INNER JOIN [lib].[LibraryMembers] AS m ON m.[MemberId] = l.[MemberId]
    WHERE (@MemberId IS NULL OR l.[MemberId] = @MemberId)
      AND (@StudentId IS NULL OR m.[StudentId] = @StudentId)
      AND (@LoanStatus IS NULL OR l.[LoanStatus] = @LoanStatus)
      AND (@OverdueOnly = 0 OR (l.[LoanStatus] = N'Active' AND l.[DueDateUtc] < @NowUtc))
    ORDER BY
        CASE WHEN l.[LoanStatus] = N'Active' THEN 0 ELSE 1 END ASC,
        l.[DueDateUtc] ASC,
        l.[LoanId] DESC;
END;
GO
