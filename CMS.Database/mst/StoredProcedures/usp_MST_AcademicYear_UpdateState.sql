-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Updates CR #2 lifecycle state and optional default flag for an academic year.

CREATE PROCEDURE [mst].[usp_MST_AcademicYear_UpdateState]
    @AcademicYearId   BIGINT,
    @LifecycleState   NVARCHAR(32),
    @IsCurrentDefault BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRAN;

    IF @IsCurrentDefault = 1
    BEGIN
        UPDATE [mst].[AcademicYears]
        SET
            [IsCurrentDefault] = 0,
            [UpdatedAtUtc]     = SYSUTCDATETIME()
        WHERE [IsCurrentDefault] = 1
          AND [AcademicYearId] <> @AcademicYearId;
    END

    UPDATE [mst].[AcademicYears]
    SET
        [LifecycleState]   = @LifecycleState,
        [IsCurrentDefault] = COALESCE(@IsCurrentDefault, [IsCurrentDefault]),
        [UpdatedAtUtc]     = SYSUTCDATETIME()
    WHERE [AcademicYearId] = @AcademicYearId;

    DECLARE @Rows INT = @@ROWCOUNT;

    COMMIT TRAN;

    SELECT @Rows AS [UpdatedCount];
END;
GO
