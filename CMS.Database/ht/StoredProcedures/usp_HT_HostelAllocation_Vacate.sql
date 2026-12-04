-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Vacates an active hostel room allocation and frees bed capacity (FR-HST-01).

CREATE PROCEDURE [ht].[usp_HT_HostelAllocation_Vacate]
    @AllocationId BIGINT,
    @VacatedDate  DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveDate DATE = ISNULL(@VacatedDate, CAST(SYSUTCDATETIME() AS DATE));
    DECLARE @RoomId BIGINT;
    DECLARE @Status NVARCHAR(24);

    BEGIN TRAN;

    SELECT TOP (1)
        @RoomId = [RoomId],
        @Status = [AllocationStatus]
    FROM [ht].[HostelAllocations] WITH (UPDLOCK, HOLDLOCK)
    WHERE [AllocationId] = @AllocationId;

    IF @RoomId IS NULL OR @Status <> N'Active'
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    UPDATE [ht].[HostelAllocations]
    SET
        [AllocationStatus] = N'Vacated',
        [VacatedDate]      = @EffectiveDate,
        [UpdatedAtUtc]     = SYSUTCDATETIME()
    WHERE [AllocationId] = @AllocationId;

    UPDATE [ht].[HostelRooms]
    SET
        [OccupiedBeds] = CASE WHEN [OccupiedBeds] > 0 THEN [OccupiedBeds] - 1 ELSE 0 END,
        [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [RoomId] = @RoomId;

    COMMIT TRAN;

    SELECT 1 AS [RowsAffected];
END;
GO
