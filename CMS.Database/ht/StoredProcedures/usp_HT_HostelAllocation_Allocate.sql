-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Atomically allocates a hostel bed checking room capacity and duplicate active student allocations (FR-HST-01).

CREATE PROCEDURE [ht].[usp_HT_HostelAllocation_Allocate]
    @RoomId            BIGINT,
    @AcademicYearId    BIGINT,
    @StudentId         BIGINT,
    @EnrolmentNo       NVARCHAR(32),
    @StudentName       NVARCHAR(150),
    @BedLabel          NVARCHAR(24) = N'Bed-1',
    @AllocatedFromDate DATE         = NULL,
    @IsMessOpted       BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @FromDate DATE = ISNULL(@AllocatedFromDate, CAST(SYSUTCDATETIME() AS DATE));
    DECLARE @HostelId BIGINT;
    DECLARE @BedCapacity INT;
    DECLARE @OccupiedBeds INT;
    DECLARE @RoomActive BIT;

    BEGIN TRAN;

    SELECT TOP (1)
        @HostelId     = [HostelId],
        @BedCapacity  = [BedCapacity],
        @OccupiedBeds = [OccupiedBeds],
        @RoomActive   = [IsActive]
    FROM [ht].[HostelRooms] WITH (UPDLOCK, HOLDLOCK)
    WHERE [RoomId] = @RoomId;

    IF @HostelId IS NULL OR @RoomActive = 0
    BEGIN
        ROLLBACK TRAN;
        SELECT -1 AS [ResultCode], N'Hostel room not found or inactive.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [AllocationId];
        RETURN;
    END

    IF @OccupiedBeds >= @BedCapacity
    BEGIN
        ROLLBACK TRAN;
        SELECT -2 AS [ResultCode], N'Selected hostel room has no remaining bed capacity.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [AllocationId];
        RETURN;
    END

    IF EXISTS
    (
        SELECT 1
        FROM [ht].[HostelAllocations] WITH (UPDLOCK, HOLDLOCK)
        WHERE [StudentId] = @StudentId
          AND [AcademicYearId] = @AcademicYearId
          AND [AllocationStatus] = N'Active'
    )
    BEGIN
        ROLLBACK TRAN;
        SELECT -3 AS [ResultCode], N'Student already has an active hostel bed allocation in this academic year.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [AllocationId];
        RETURN;
    END

    INSERT INTO [ht].[HostelAllocations]
    ([RoomId], [HostelId], [AcademicYearId], [StudentId], [EnrolmentNo], [StudentName], [BedLabel], [AllocatedFromDate], [AllocationStatus], [IsMessOpted])
    VALUES
    (@RoomId, @HostelId, @AcademicYearId, @StudentId, @EnrolmentNo, @StudentName, @BedLabel, @FromDate, N'Active', @IsMessOpted);

    DECLARE @AllocationId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    UPDATE [ht].[HostelRooms]
    SET [OccupiedBeds] = [OccupiedBeds] + 1, [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [RoomId] = @RoomId;

    COMMIT TRAN;

    SELECT 0 AS [ResultCode], N'Hostel bed allocated.' AS [ResultMessage], @AllocationId AS [AllocationId];
END;
GO
