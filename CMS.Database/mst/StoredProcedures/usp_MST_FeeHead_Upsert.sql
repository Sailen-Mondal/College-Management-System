-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a fee head by ID or unique FeeHeadCode (FR-MST-04, FR-MST-05).

CREATE PROCEDURE [mst].[usp_MST_FeeHead_Upsert]
    @FeeHeadId    BIGINT        = NULL,
    @FeeHeadCode  NVARCHAR(32),
    @FeeHeadName  NVARCHAR(128),
    @Category     NVARCHAR(32),
    @IsRefundable BIT           = 0,
    @IsActive     BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @FeeHeadId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [FeeHeadId]
        FROM [mst].[FeeHeads]
        WHERE [FeeHeadCode] = @FeeHeadCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[FeeHeads]
        (
            [FeeHeadCode],
            [FeeHeadName],
            [Category],
            [IsRefundable],
            [IsActive]
        )
        VALUES
        (
            @FeeHeadCode,
            @FeeHeadName,
            @Category,
            @IsRefundable,
            @IsActive
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[FeeHeads]
        SET
            [FeeHeadCode]  = @FeeHeadCode,
            [FeeHeadName]  = @FeeHeadName,
            [Category]     = @Category,
            [IsRefundable] = @IsRefundable,
            [IsActive]     = @IsActive
        WHERE [FeeHeadId] = @TargetId;
    END

    SELECT @TargetId AS [FeeHeadId];
END;
GO
