-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Cancels an open OPAC reservation and releases any held copy back to Available (FR-LIB-04).

CREATE PROCEDURE [lib].[usp_LIB_Reservation_Cancel]
    @ReservationId BIGINT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @BookId BIGINT;
    DECLARE @OldStatus NVARCHAR(24);

    BEGIN TRAN;

    SELECT TOP (1)
        @BookId    = [BookId],
        @OldStatus = [Status]
    FROM [lib].[BookReservations] WITH (UPDLOCK, HOLDLOCK)
    WHERE [ReservationId] = @ReservationId;

    IF @BookId IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    UPDATE [lib].[BookReservations]
    SET [Status] = N'Cancelled', [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [ReservationId] = @ReservationId
      AND [Status] IN (N'Pending', N'ReadyForPickup');

    DECLARE @Updated INT = @@ROWCOUNT;

    IF @Updated > 0 AND @OldStatus = N'ReadyForPickup'
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM [lib].[BookReservations] WHERE [BookId] = @BookId AND [Status] = N'ReadyForPickup')
        BEGIN
            ;WITH [HeldCopy] AS
            (
                SELECT TOP (1) [CopyId]
                FROM [lib].[BookCopies]
                WHERE [BookId] = @BookId AND [CopyStatus] = N'Reserved'
                ORDER BY [UpdatedAtUtc] DESC
            )
            UPDATE bc
            SET [CopyStatus] = N'Available', [UpdatedAtUtc] = SYSUTCDATETIME()
            FROM [lib].[BookCopies] AS bc
            INNER JOIN [HeldCopy] AS hc ON hc.[CopyId] = bc.[CopyId];
        END
    END

    COMMIT TRAN;

    SELECT @Updated AS [RowsAffected];
END;
GO
