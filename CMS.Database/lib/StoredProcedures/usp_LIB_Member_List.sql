-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists Library borrower members with current active loan and pending fine summaries (FR-LIB-02).

CREATE PROCEDURE [lib].[usp_LIB_Member_List]
    @MemberType NVARCHAR(32)  = NULL,
    @StudentId  BIGINT        = NULL,
    @FacultyId  BIGINT        = NULL,
    @SearchTerm NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @LikeTerm NVARCHAR(154) = CASE
        WHEN @SearchTerm IS NULL OR LTRIM(RTRIM(@SearchTerm)) = N'' THEN NULL
        ELSE N'%' + LTRIM(RTRIM(@SearchTerm)) + N'%'
    END;

    ;WITH [ActiveLoans] AS
    (
        SELECT [MemberId], COUNT(*) AS [ActiveLoanCount]
        FROM [lib].[BookLoans]
        WHERE [LoanStatus] = N'Active'
        GROUP BY [MemberId]
    ),
    [PendingFines] AS
    (
        SELECT [MemberId], SUM([FineAmountInr]) AS [PendingFineInr]
        FROM [lib].[LibraryFines]
        WHERE [FineStatus] = N'Pending'
        GROUP BY [MemberId]
    )
    SELECT
        m.[MemberId],
        m.[MemberCode],
        m.[MemberType],
        m.[StudentId],
        m.[FacultyId],
        m.[UserId],
        m.[FullName],
        m.[Email],
        m.[Mobile],
        m.[DepartmentId],
        d.[DepartmentCode],
        m.[IsBlocked],
        m.[BlockReason],
        m.[IsActive],
        ISNULL(al.[ActiveLoanCount], 0) AS [ActiveLoanCount],
        ISNULL(pf.[PendingFineInr], 0.00) AS [PendingFineInr]
    FROM [lib].[LibraryMembers] AS m
    LEFT JOIN [mst].[Departments] AS d ON d.[DepartmentId] = m.[DepartmentId]
    LEFT JOIN [ActiveLoans] AS al ON al.[MemberId] = m.[MemberId]
    LEFT JOIN [PendingFines] AS pf ON pf.[MemberId] = m.[MemberId]
    WHERE (@MemberType IS NULL OR m.[MemberType] = @MemberType)
      AND (@StudentId IS NULL OR m.[StudentId] = @StudentId)
      AND (@FacultyId IS NULL OR m.[FacultyId] = @FacultyId)
      AND (
          @LikeTerm IS NULL
          OR m.[FullName] LIKE @LikeTerm
          OR m.[MemberCode] LIKE @LikeTerm
          OR m.[Email] LIKE @LikeTerm
      )
    ORDER BY m.[MemberCode] ASC;
END;
GO
