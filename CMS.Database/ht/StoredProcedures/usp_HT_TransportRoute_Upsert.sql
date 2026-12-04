-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a transport route (FR-TRN-01, FR-TRN-02).

CREATE PROCEDURE [ht].[usp_HT_TransportRoute_Upsert]
    @RouteId           BIGINT         = NULL,
    @RouteCode         NVARCHAR(24),
    @RouteName         NVARCHAR(150),
    @StartPoint        NVARCHAR(120),
    @EndPoint          NVARCHAR(120),
    @DefaultTermFeeInr DECIMAL(10, 2),
    @IsActive          BIT            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@RouteId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [ht].[TransportRoutes]
        SET
            [RouteCode]         = @RouteCode,
            [RouteName]         = @RouteName,
            [StartPoint]        = @StartPoint,
            [EndPoint]          = @EndPoint,
            [DefaultTermFeeInr] = @DefaultTermFeeInr,
            [IsActive]          = @IsActive,
            [UpdatedAtUtc]      = SYSUTCDATETIME()
        WHERE [RouteId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [RouteId]
        FROM [ht].[TransportRoutes]
        WHERE [RouteCode] = @RouteCode;

        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [ht].[TransportRoutes]
            SET
                [RouteName]         = @RouteName,
                [StartPoint]        = @StartPoint,
                [EndPoint]          = @EndPoint,
                [DefaultTermFeeInr] = @DefaultTermFeeInr,
                [IsActive]          = @IsActive,
                [UpdatedAtUtc]      = SYSUTCDATETIME()
            WHERE [RouteId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [ht].[TransportRoutes]
            ([RouteCode], [RouteName], [StartPoint], [EndPoint], [DefaultTermFeeInr], [IsActive])
            VALUES
            (@RouteCode, @RouteName, @StartPoint, @EndPoint, @DefaultTermFeeInr, @IsActive);
            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [RouteId];
END;
GO
