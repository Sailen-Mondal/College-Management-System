-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a hostel building record (FR-HST-01, FR-HST-02).

CREATE PROCEDURE [ht].[usp_HT_Hostel_Upsert]
    @HostelId            BIGINT         = NULL,
    @HostelCode          NVARCHAR(24),
    @HostelName          NVARCHAR(150),
    @HostelType          NVARCHAR(16),
    @WardenName          NVARCHAR(120),
    @ContactPhone        NVARCHAR(20),
    @MonthlyHostelFeeInr DECIMAL(10, 2),
    @MonthlyMessFeeInr   DECIMAL(10, 2),
    @IsActive            BIT            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@HostelId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [ht].[Hostels]
        SET
            [HostelCode]          = @HostelCode,
            [HostelName]          = @HostelName,
            [HostelType]          = @HostelType,
            [WardenName]          = @WardenName,
            [ContactPhone]        = @ContactPhone,
            [MonthlyHostelFeeInr] = @MonthlyHostelFeeInr,
            [MonthlyMessFeeInr]   = @MonthlyMessFeeInr,
            [IsActive]            = @IsActive,
            [UpdatedAtUtc]        = SYSUTCDATETIME()
        WHERE [HostelId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [HostelId]
        FROM [ht].[Hostels]
        WHERE [HostelCode] = @HostelCode;

        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [ht].[Hostels]
            SET
                [HostelName]          = @HostelName,
                [HostelType]          = @HostelType,
                [WardenName]          = @WardenName,
                [ContactPhone]        = @ContactPhone,
                [MonthlyHostelFeeInr] = @MonthlyHostelFeeInr,
                [MonthlyMessFeeInr]   = @MonthlyMessFeeInr,
                [IsActive]            = @IsActive,
                [UpdatedAtUtc]        = SYSUTCDATETIME()
            WHERE [HostelId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [ht].[Hostels]
            ([HostelCode], [HostelName], [HostelType], [WardenName], [ContactPhone], [MonthlyHostelFeeInr], [MonthlyMessFeeInr], [IsActive])
            VALUES
            (@HostelCode, @HostelName, @HostelType, @WardenName, @ContactPhone, @MonthlyHostelFeeInr, @MonthlyMessFeeInr, @IsActive);
            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [HostelId];
END;
GO
