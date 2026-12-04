-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Places an OPAC hold reservation while preventing duplicate active holds by the same member (FR-LIB-04).

CREATE PROCEDURE [lib].[usp_LIB_Reservation_Create]
    @BookId   BIGINT,
    @MemberId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF NOT EXISTS (SELECT 1 FROM [lib].[Books] WHERE [BookId] = @BookId AND [IsActive] = 1)
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Book title not found or inactive.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [ReservationId];
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM [lib].[LibraryMembers] WHERE [MemberId] = @MemberId AND [IsActive] = 1 AND [IsBlocked] = 0)
    BEGIN
        ROLLBACK TRAN;
        SELECT -3 AS [ResultCode], N'Library member is inactive or blocked.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [ReservationId];
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM [lib].[BookReservations] WITH (UPDLOCK, HOLDLOCK)
        WHERE [BookId] = @BookId
          AND [MemberId] = @MemberId
          AND [Status] IN (N'Pending', N'ReadyForPickup')
    )
    BEGIN
        ROLLBACK TRAN;
        SELECT -5 AS [ResultCode], N'An active reservation already exists for this book and member.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [ReservationId];
        RETURN;
    END

    INSERT INTO [lib].[BookReservations] ([BookId], [MemberId], [Status])
    VALUES (@BookId, @MemberId, N'Pending');

    DECLARE @ReservationId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    COMMIT TRAN;

    SELECT 0 AS [ResultCode], N'Reservation placed.' AS [ResultMessage], @ReservationId AS [ReservationId];
END;
GO
