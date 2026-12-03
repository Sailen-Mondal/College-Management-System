-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a classroom, laboratory, or hall by RoomId or unique RoomCode (FR-TT-01).

CREATE PROCEDURE [tt].[usp_TT_Room_Upsert]
    @RoomId       BIGINT        = NULL,
    @DepartmentId BIGINT        = NULL,
    @RoomCode     NVARCHAR(32),
    @RoomName     NVARCHAR(120),
    @BuildingName NVARCHAR(80)  = N'Main Academic Block',
    @FloorLabel   NVARCHAR(32)  = NULL,
    @RoomType     NVARCHAR(24)  = N'Classroom',
    @Capacity     INT,
    @HasProjector BIT           = 1,
    @HasComputers BIT           = 0,
    @IsActive     BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @DepartmentId IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [mst].[Departments] WHERE [DepartmentId] = @DepartmentId)
    BEGIN
        THROW 50102, N'Target department does not exist.', 1;
    END;

    IF @Capacity < 1 OR @Capacity > 1000
    BEGIN
        THROW 50102, N'Room capacity must be between 1 and 1000.', 1;
    END;

    DECLARE @TargetId BIGINT = @RoomId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [RoomId]
        FROM [tt].[Rooms]
        WHERE [RoomCode] = @RoomCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [tt].[Rooms]
        (
            [DepartmentId],
            [RoomCode],
            [RoomName],
            [BuildingName],
            [FloorLabel],
            [RoomType],
            [Capacity],
            [HasProjector],
            [HasComputers],
            [IsActive],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @DepartmentId,
            @RoomCode,
            @RoomName,
            @BuildingName,
            @FloorLabel,
            @RoomType,
            @Capacity,
            @HasProjector,
            @HasComputers,
            @IsActive,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [tt].[Rooms]
        SET
            [DepartmentId] = @DepartmentId,
            [RoomCode]     = @RoomCode,
            [RoomName]     = @RoomName,
            [BuildingName] = @BuildingName,
            [FloorLabel]   = @FloorLabel,
            [RoomType]     = @RoomType,
            [Capacity]     = @Capacity,
            [HasProjector] = @HasProjector,
            [HasComputers] = @HasComputers,
            [IsActive]     = @IsActive,
            [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [RoomId] = @TargetId;
    END

    SELECT @TargetId AS [RoomId];
END;
GO
