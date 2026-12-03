-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores OPAC book hold/reservation queue entries (FR-LIB-04).

CREATE TABLE [lib].[BookReservations]
(
    [ReservationId] BIGINT       IDENTITY(1, 1) NOT NULL,
    [BookId]        BIGINT       NOT NULL,
    [MemberId]      BIGINT       NOT NULL,
    [ReservedAtUtc] DATETIME2(3) NOT NULL CONSTRAINT [DF_lib_Reservations_ReservedAt] DEFAULT (SYSUTCDATETIME()),
    [ReadyAtUtc]    DATETIME2(3) NULL,
    [ExpiresAtUtc]  DATETIME2(3) NULL,
    [Status]        NVARCHAR(24) NOT NULL CONSTRAINT [DF_lib_Reservations_Status] DEFAULT (N'Pending'),
    [UpdatedAtUtc]  DATETIME2(3) NOT NULL CONSTRAINT [DF_lib_Reservations_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_lib_BookReservations] PRIMARY KEY CLUSTERED ([ReservationId] ASC),
    CONSTRAINT [FK_lib_Reservations_Book] FOREIGN KEY ([BookId]) REFERENCES [lib].[Books] ([BookId]),
    CONSTRAINT [FK_lib_Reservations_Member] FOREIGN KEY ([MemberId]) REFERENCES [lib].[LibraryMembers] ([MemberId]),
    CONSTRAINT [CK_lib_BookReservations_Status] CHECK ([Status] IN (N'Pending', N'ReadyForPickup', N'Fulfilled', N'Cancelled', N'Expired'))
);
GO

CREATE NONCLUSTERED INDEX [IX_lib_BookReservations_Book_Status]
    ON [lib].[BookReservations] ([BookId], [Status], [ReservedAtUtc]);
GO
