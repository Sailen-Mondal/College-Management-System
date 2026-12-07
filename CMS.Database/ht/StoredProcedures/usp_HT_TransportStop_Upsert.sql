-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a transport route stop and stop-wise INR fee tariff (FR-TRN-01, FR-TRN-02).

CREATE PROCEDURE [ht].[usp_HT_TransportStop_Upsert]
    @StopId          BIGINT         = NULL,
    @RouteId         BIGINT,
    @StopName        NVARCHAR(120),
    @StopOrder       INT,
    @PickupTimeLabel NVARCHAR(24),
    @TermFeeInr      DECIMAL(10, 2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@StopId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [ht].[TransportStops]
        SET
            [RouteId]         = @RouteId,
            [StopName]        = @StopName,
            [StopOrder]       = @StopOrder,
            [PickupTimeLabel] = @PickupTimeLabel,
            [TermFeeInr]      = @TermFeeInr
        WHERE [StopId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [StopId]
        FROM [ht].[TransportStops]
        WHERE [RouteId] = @RouteId AND [StopName] = @StopName;

        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [ht].[TransportStops]
            SET [StopOrder] = @StopOrder, [PickupTimeLabel] = @PickupTimeLabel, [TermFeeInr] = @TermFeeInr
            WHERE [StopId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [ht].[TransportStops] ([RouteId], [StopName], [StopOrder], [PickupTimeLabel], [TermFeeInr])
            VALUES (@RouteId, @StopName, @StopOrder, @PickupTimeLabel, @TermFeeInr);
            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [StopId];
END;
GO
