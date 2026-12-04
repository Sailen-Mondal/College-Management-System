-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Searches Library OPAC and book catalogue with real-time copy availability and active hold counts (FR-LIB-01, FR-LIB-04).

CREATE PROCEDURE [lib].[usp_LIB_Book_List]
    @SearchTerm   NVARCHAR(150) = NULL,
    @Category     NVARCHAR(80)  = NULL,
    @DepartmentId BIGINT        = NULL,
    @ActiveOnly   BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @LikeTerm NVARCHAR(154) = CASE
        WHEN @SearchTerm IS NULL OR LTRIM(RTRIM(@SearchTerm)) = N'' THEN NULL
        ELSE N'%' + LTRIM(RTRIM(@SearchTerm)) + N'%'
    END;

    ;WITH [CopySummary] AS
    (
        SELECT
            bc.[BookId],
            COUNT(*) AS [TotalCopies],
            SUM(CASE WHEN bc.[CopyStatus] = N'Available' THEN 1 ELSE 0 END) AS [AvailableCopies],
            SUM(CASE WHEN bc.[CopyStatus] = N'Issued' THEN 1 ELSE 0 END) AS [IssuedCopies]
        FROM [lib].[BookCopies] AS bc
        WHERE bc.[CopyStatus] <> N'Retired'
        GROUP BY bc.[BookId]
    ),
    [ReservationSummary] AS
    (
        SELECT
            br.[BookId],
            COUNT(*) AS [ActiveReservations]
        FROM [lib].[BookReservations] AS br
        WHERE br.[Status] IN (N'Pending', N'ReadyForPickup')
        GROUP BY br.[BookId]
    )
    SELECT
        b.[BookId],
        b.[ISBN13],
        b.[Title],
        b.[Authors],
        b.[Publisher],
        b.[PublicationYear],
        b.[Category],
        b.[DepartmentId],
        d.[DepartmentCode],
        b.[ShelfLocation],
        b.[ReplacementCostInr],
        b.[IsActive],
        ISNULL(cs.[TotalCopies], 0) AS [TotalCopies],
        ISNULL(cs.[AvailableCopies], 0) AS [AvailableCopies],
        ISNULL(cs.[IssuedCopies], 0) AS [IssuedCopies],
        ISNULL(rs.[ActiveReservations], 0) AS [ActiveReservations],
        b.[UpdatedAtUtc]
    FROM [lib].[Books] AS b
    LEFT JOIN [mst].[Departments] AS d ON d.[DepartmentId] = b.[DepartmentId]
    LEFT JOIN [CopySummary] AS cs ON cs.[BookId] = b.[BookId]
    LEFT JOIN [ReservationSummary] AS rs ON rs.[BookId] = b.[BookId]
    WHERE (@ActiveOnly IS NULL OR (@ActiveOnly = 1 AND b.[IsActive] = 1) OR @ActiveOnly = 0)
      AND (@Category IS NULL OR b.[Category] = @Category)
      AND (@DepartmentId IS NULL OR b.[DepartmentId] = @DepartmentId)
      AND (
          @LikeTerm IS NULL
          OR b.[Title] LIKE @LikeTerm
          OR b.[Authors] LIKE @LikeTerm
          OR b.[ISBN13] LIKE @LikeTerm
          OR b.[Category] LIKE @LikeTerm
      )
    ORDER BY b.[Title] ASC, b.[BookId] ASC;
END;
GO
