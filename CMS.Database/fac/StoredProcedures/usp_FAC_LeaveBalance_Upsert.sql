-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or adjusts a faculty member's annual leave balance while enforcing quota invariants (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveBalance_Upsert]
    @FacultyId          BIGINT,
    @AcademicYearId     BIGINT,
    @LeaveTypeId        BIGINT,
    @AllocatedDays      DECIMAL(5, 1),
    @CarriedForwardDays DECIMAL(5, 1) = 0.0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM [fac].[FacultyProfiles] WHERE [FacultyId] = @FacultyId)
    BEGIN
        THROW 50021, N'Faculty profile does not exist.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [fac].[LeaveTypes] WHERE [LeaveTypeId] = @LeaveTypeId AND [IsActive] = 1)
    BEGIN
        THROW 50022, N'Leave type does not exist or is inactive.', 1;
    END;

    BEGIN TRAN;

    DECLARE @TargetId BIGINT;
    SELECT @TargetId = [LeaveBalanceId]
    FROM [fac].[LeaveBalances] WITH (UPDLOCK, HOLDLOCK)
    WHERE [FacultyId] = @FacultyId
      AND [AcademicYearId] = @AcademicYearId
      AND [LeaveTypeId] = @LeaveTypeId;

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [fac].[LeaveBalances]
        (
            [FacultyId],
            [AcademicYearId],
            [LeaveTypeId],
            [AllocatedDays],
            [CarriedForwardDays],
            [UsedDays],
            [PendingDays],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @FacultyId,
            @AcademicYearId,
            @LeaveTypeId,
            @AllocatedDays,
            @CarriedForwardDays,
            0.0,
            0.0,
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        DECLARE @Used DECIMAL(5, 1);
        DECLARE @Pending DECIMAL(5, 1);

        SELECT @Used = [UsedDays], @Pending = [PendingDays]
        FROM [fac].[LeaveBalances]
        WHERE [LeaveBalanceId] = @TargetId;

        IF (@Used + @Pending) > (@AllocatedDays + @CarriedForwardDays)
        BEGIN
            ROLLBACK TRAN;
            THROW 50023, N'Allocated and carried forward days cannot be less than already used and pending leave days.', 1;
        END;

        UPDATE [fac].[LeaveBalances]
        SET
            [AllocatedDays]      = @AllocatedDays,
            [CarriedForwardDays] = @CarriedForwardDays,
            [UpdatedAtUtc]       = SYSUTCDATETIME()
        WHERE [LeaveBalanceId] = @TargetId;
    END

    COMMIT TRAN;

    SELECT @TargetId AS [LeaveBalanceId];
END;
GO
