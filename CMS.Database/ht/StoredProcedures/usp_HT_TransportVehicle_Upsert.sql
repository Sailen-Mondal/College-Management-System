-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a transport vehicle and driver record (FR-TRN-01).

CREATE PROCEDURE [ht].[usp_HT_TransportVehicle_Upsert]
    @VehicleId      BIGINT        = NULL,
    @RegistrationNo NVARCHAR(32),
    @RouteId        BIGINT,
    @VehicleType    NVARCHAR(24)  = N'Bus',
    @SeatCapacity   INT,
    @DriverName     NVARCHAR(120),
    @DriverPhone    NVARCHAR(20),
    @IsActive       BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@VehicleId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [ht].[TransportVehicles]
        SET
            [RegistrationNo] = @RegistrationNo,
            [RouteId]        = @RouteId,
            [VehicleType]    = @VehicleType,
            [SeatCapacity]   = @SeatCapacity,
            [DriverName]     = @DriverName,
            [DriverPhone]    = @DriverPhone,
            [IsActive]       = @IsActive,
            [UpdatedAtUtc]   = SYSUTCDATETIME()
        WHERE [VehicleId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [VehicleId]
        FROM [ht].[TransportVehicles]
        WHERE [RegistrationNo] = @RegistrationNo;

        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [ht].[TransportVehicles]
            SET
                [RouteId]      = @RouteId,
                [VehicleType]  = @VehicleType,
                [SeatCapacity] = @SeatCapacity,
                [DriverName]   = @DriverName,
                [DriverPhone]  = @DriverPhone,
                [IsActive]     = @IsActive,
                [UpdatedAtUtc] = SYSUTCDATETIME()
            WHERE [VehicleId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [ht].[TransportVehicles]
            ([RegistrationNo], [RouteId], [VehicleType], [SeatCapacity], [OccupiedSeats], [DriverName], [DriverPhone], [IsActive])
            VALUES
            (@RegistrationNo, @RouteId, @VehicleType, @SeatCapacity, 0, @DriverName, @DriverPhone, @IsActive);
            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [VehicleId];
END;
GO
