-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a barcoded physical copy for a Library book (FR-LIB-01).

CREATE PROCEDURE [lib].[usp_LIB_Copy_Upsert]
    @CopyId          BIGINT       = NULL,
    @BookId          BIGINT,
    @Barcode         NVARCHAR(48),
    @AccessionNo     NVARCHAR(48),
    @ConditionStatus NVARCHAR(32) = N'Good',
    @CopyStatus      NVARCHAR(32) = N'Available',
    @AcquiredDate    DATE         = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveCopyId BIGINT = ISNULL(@CopyId, 0);

    IF @EffectiveCopyId > 0
    BEGIN
        UPDATE [lib].[BookCopies]
        SET
            [BookId]          = @BookId,
            [Barcode]         = @Barcode,
            [AccessionNo]     = @AccessionNo,
            [ConditionStatus] = @ConditionStatus,
            [CopyStatus]      = @CopyStatus,
            [AcquiredDate]    = @AcquiredDate,
            [UpdatedAtUtc]    = SYSUTCDATETIME()
        WHERE [CopyId] = @EffectiveCopyId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveCopyId = [CopyId]
        FROM [lib].[BookCopies]
        WHERE [Barcode] = @Barcode;

        IF @EffectiveCopyId IS NOT NULL AND @EffectiveCopyId > 0
        BEGIN
            UPDATE [lib].[BookCopies]
            SET
                [BookId]          = @BookId,
                [AccessionNo]     = @AccessionNo,
                [ConditionStatus] = @ConditionStatus,
                [CopyStatus]      = @CopyStatus,
                [AcquiredDate]    = @AcquiredDate,
                [UpdatedAtUtc]    = SYSUTCDATETIME()
            WHERE [CopyId] = @EffectiveCopyId;
        END
        ELSE
        BEGIN
            INSERT INTO [lib].[BookCopies]
            (
                [BookId], [Barcode], [AccessionNo], [ConditionStatus], [CopyStatus], [AcquiredDate]
            )
            VALUES
            (
                @BookId, @Barcode, @AccessionNo, @ConditionStatus, @CopyStatus, @AcquiredDate
            );

            SET @EffectiveCopyId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveCopyId AS [CopyId];
END;
GO
