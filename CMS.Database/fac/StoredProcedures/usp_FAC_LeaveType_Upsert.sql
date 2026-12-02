-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a faculty leave type by LeaveTypeId or LeaveCode (FR-FAC-03, FR-FAC-05).

CREATE PROCEDURE [fac].[usp_FAC_LeaveType_Upsert]
    @LeaveTypeId        BIGINT        = NULL,
    @LeaveCode          NVARCHAR(16),
    @LeaveName          NVARCHAR(80),
    @DefaultAnnualQuota DECIMAL(5, 1) = 12.0,
    @IsPaid             BIT           = 1,
    @AllowCarryForward  BIT           = 0,
    @MaxConsecutiveDays INT           = 30,
    @RequiresDocument   BIT           = 0,
    @IsActive           BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @LeaveTypeId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [LeaveTypeId]
        FROM [fac].[LeaveTypes]
        WHERE [LeaveCode] = @LeaveCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [fac].[LeaveTypes]
        (
            [LeaveCode],
            [LeaveName],
            [DefaultAnnualQuota],
            [IsPaid],
            [AllowCarryForward],
            [MaxConsecutiveDays],
            [RequiresDocument],
            [IsActive],
            [CreatedAtUtc]
        )
        VALUES
        (
            @LeaveCode,
            @LeaveName,
            @DefaultAnnualQuota,
            @IsPaid,
            @AllowCarryForward,
            @MaxConsecutiveDays,
            @RequiresDocument,
            @IsActive,
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [fac].[LeaveTypes]
        SET
            [LeaveCode]          = @LeaveCode,
            [LeaveName]          = @LeaveName,
            [DefaultAnnualQuota] = @DefaultAnnualQuota,
            [IsPaid]             = @IsPaid,
            [AllowCarryForward]  = @AllowCarryForward,
            [MaxConsecutiveDays] = @MaxConsecutiveDays,
            [RequiresDocument]   = @RequiresDocument,
            [IsActive]           = @IsActive
        WHERE [LeaveTypeId] = @TargetId;
    END

    SELECT @TargetId AS [LeaveTypeId];
END;
GO
