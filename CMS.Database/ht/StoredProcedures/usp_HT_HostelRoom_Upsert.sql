-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a hostel room record (FR-HST-01).

CREATE PROCEDURE [ht].[usp_HT_HostelRoom_Upsert]
    @RoomId      BIGINT       = NULL,
    @HostelId    BIGINT,
    @BlockName   NVARCHAR(40),
    @RoomNumber  NVARCHAR(24),
    @FloorNumber INT          = 1,
    @RoomType    NVARCHAR(24) = N'Double',
    @BedCapacity INT,
    @IsActive    BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@RoomId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [ht].[HostelRooms]
        SET
            [HostelId]     = @HostelId,
            [BlockName]    = @BlockName,
            [RoomNumber]   = @RoomNumber,
            [FloorNumber]  = @FloorNumber,
            [RoomType]     = @RoomType,
            [BedCapacity]  = @BedCapacity,
            [IsActive]     = @IsActive,
            [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [RoomId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [RoomId]
        FROM [ht].[HostelRooms]
        WHERE [HostelId] = @HostelId AND [BlockName] = @BlockName AND [RoomNumber] = @RoomNumber;

        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [ht].[HostelRooms]
            SET
                [FloorNumber]  = @FloorNumber,
                [RoomType]     = @RoomType,
                [BedCapacity]  = @BedCapacity,
                [IsActive]     = @IsActive,
                [UpdatedAtUtc] = SYSUTCDATETIME()
            WHERE [RoomId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [ht].[HostelRooms]
            ([HostelId], [BlockName], [RoomNumber], [FloorNumber], [RoomType], [BedCapacity], [OccupiedBeds], [IsActive])
            VALUES
            (@HostelId, @BlockName, @RoomNumber, @FloorNumber, @RoomType, @BedCapacity, 0, @IsActive);
            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [RoomId];
END;
GO
