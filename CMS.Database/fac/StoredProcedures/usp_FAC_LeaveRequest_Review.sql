-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Approves, recommends (HOD), rejects, or cancels a leave request and reconciles LeaveBalances atomically (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveRequest_Review]
    @LeaveRequestId   BIGINT,
    @NewStatus        NVARCHAR(24),
    @ReviewedByUserId BIGINT        = NULL,
    @ReviewedByRole   NVARCHAR(32)  = NULL,
    @ReviewerRemarks  NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @NewStatus NOT IN (N'HodApproved', N'Approved', N'Rejected', N'Cancelled')
    BEGIN
        THROW 50026, N'Invalid leave review target status.', 1;
    END;

    BEGIN TRAN;

    DECLARE @FacultyId BIGINT;
    DECLARE @AcademicYearId BIGINT;
    DECLARE @LeaveTypeId BIGINT;
    DECLARE @TotalDays DECIMAL(5, 1);
    DECLARE @CurrentStatus NVARCHAR(24);

    SELECT
        @FacultyId      = [FacultyId],
        @AcademicYearId = [AcademicYearId],
        @LeaveTypeId    = [LeaveTypeId],
        @TotalDays      = [TotalDays],
        @CurrentStatus  = [Status]
    FROM [fac].[FacultyLeaveRequests] WITH (UPDLOCK, HOLDLOCK)
    WHERE [LeaveRequestId] = @LeaveRequestId;

    IF @CurrentStatus IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50029, N'Leave request was not found.', 1;
    END;

    IF @NewStatus = N'HodApproved' AND @CurrentStatus <> N'Pending'
    BEGIN
        ROLLBACK TRAN;
        THROW 50026, N'Only Pending leave requests can transition to HodApproved.', 1;
    END;

    IF @NewStatus IN (N'Approved', N'Rejected') AND @CurrentStatus NOT IN (N'Pending', N'HodApproved')
    BEGIN
        ROLLBACK TRAN;
        THROW 50026, N'Only Pending or HodApproved leave requests can be Approved or Rejected.', 1;
    END;

    IF @NewStatus = N'Cancelled' AND @CurrentStatus NOT IN (N'Pending', N'HodApproved', N'Approved')
    BEGIN
        ROLLBACK TRAN;
        THROW 50026, N'Cancelled or Rejected leave requests cannot be cancelled again.', 1;
    END;

    DECLARE @LeaveBalanceId BIGINT;
    SELECT @LeaveBalanceId = [LeaveBalanceId]
    FROM [fac].[LeaveBalances] WITH (UPDLOCK, HOLDLOCK)
    WHERE [FacultyId] = @FacultyId
      AND [AcademicYearId] = @AcademicYearId
      AND [LeaveTypeId] = @LeaveTypeId;

    IF @LeaveBalanceId IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50023, N'Leave balance row missing for this leave request.', 1;
    END;

    IF @NewStatus = N'Approved'
    BEGIN
        UPDATE [fac].[LeaveBalances]
        SET
            [PendingDays]  = CASE WHEN [PendingDays] >= @TotalDays THEN [PendingDays] - @TotalDays ELSE 0.0 END,
            [UsedDays]     = [UsedDays] + @TotalDays,
            [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [LeaveBalanceId] = @LeaveBalanceId;
    END
    ELSE IF @NewStatus = N'Rejected'
    BEGIN
        UPDATE [fac].[LeaveBalances]
        SET
            [PendingDays]  = CASE WHEN [PendingDays] >= @TotalDays THEN [PendingDays] - @TotalDays ELSE 0.0 END,
            [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [LeaveBalanceId] = @LeaveBalanceId;
    END
    ELSE IF @NewStatus = N'Cancelled'
    BEGIN
        IF @CurrentStatus = N'Approved'
        BEGIN
            UPDATE [fac].[LeaveBalances]
            SET
                [UsedDays]     = CASE WHEN [UsedDays] >= @TotalDays THEN [UsedDays] - @TotalDays ELSE 0.0 END,
                [UpdatedAtUtc] = SYSUTCDATETIME()
            WHERE [LeaveBalanceId] = @LeaveBalanceId;
        END
        ELSE
        BEGIN
            UPDATE [fac].[LeaveBalances]
            SET
                [PendingDays]  = CASE WHEN [PendingDays] >= @TotalDays THEN [PendingDays] - @TotalDays ELSE 0.0 END,
                [UpdatedAtUtc] = SYSUTCDATETIME()
            WHERE [LeaveBalanceId] = @LeaveBalanceId;
        END
    END

    UPDATE [fac].[FacultyLeaveRequests]
    SET
        [Status]           = @NewStatus,
        [ReviewedByUserId] = @ReviewedByUserId,
        [ReviewedByRole]   = @ReviewedByRole,
        [ReviewerRemarks]  = @ReviewerRemarks,
        [ReviewedAtUtc]    = SYSUTCDATETIME(),
        [UpdatedAtUtc]     = SYSUTCDATETIME()
    WHERE [LeaveRequestId] = @LeaveRequestId;

    DECLARE @Rows INT = @@ROWCOUNT;

    COMMIT TRAN;

    SELECT @Rows AS [UpdatedCount];
END;
GO
