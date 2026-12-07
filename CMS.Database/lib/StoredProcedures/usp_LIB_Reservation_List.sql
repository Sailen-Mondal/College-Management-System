-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists OPAC book reservations filtered by member, student, book, or status (FR-LIB-04).

CREATE PROCEDURE [lib].[usp_LIB_Reservation_List]
    @BookId    BIGINT       = NULL,
    @MemberId  BIGINT       = NULL,
    @StudentId BIGINT       = NULL,
    @Status    NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.[ReservationId],
        r.[BookId],
        b.[ISBN13],
        b.[Title] AS [BookTitle],
        r.[MemberId],
        m.[MemberCode],
        m.[StudentId],
        m.[FullName] AS [MemberName],
        r.[ReservedAtUtc],
        r.[ReadyAtUtc],
        r.[ExpiresAtUtc],
        r.[Status]
    FROM [lib].[BookReservations] AS r
    INNER JOIN [lib].[Books] AS b ON b.[BookId] = r.[BookId]
    INNER JOIN [lib].[LibraryMembers] AS m ON m.[MemberId] = r.[MemberId]
    WHERE (@BookId IS NULL OR r.[BookId] = @BookId)
      AND (@MemberId IS NULL OR r.[MemberId] = @MemberId)
      AND (@StudentId IS NULL OR m.[StudentId] = @StudentId)
      AND (@Status IS NULL OR r.[Status] = @Status)
    ORDER BY r.[ReservedAtUtc] DESC, r.[ReservationId] DESC;
END;
GO
