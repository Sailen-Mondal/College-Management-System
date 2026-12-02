-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Submits a faculty leave request atomically, checking overlaps and reserving PendingDays in LeaveBalances (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveRequest_Apply]
    @FacultyId           BIGINT,
    @AcademicYearId      BIGINT,
    @LeaveTypeId         BIGINT,
    @FromDate            DATE,
    @ToDate              DATE,
    @TotalDays           DECIMAL(5, 1),
    @IsHalfDay           BIT           = 0,
    @Reason              NVARCHAR(500),
    @SubstituteFacultyId BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @ToDate < @FromDate
    BEGIN
        THROW 50020, N'Leave ToDate cannot be earlier than FromDate.', 1;
    END;

    IF @TotalDays <= 0
    BEGIN
        THROW 50020, N'TotalDays must be greater than zero.', 1;
    END;

    IF NOT EXISTS (SELECT 1 FROM [fac].[FacultyProfiles] WHERE [FacultyId] = @FacultyId AND [EmploymentStatus] = N'Active')
    BEGIN
        THROW 50021, N'Faculty profile does not exist or is not Active.', 1;
    END;

    DECLARE @MaxConsec INT;
    SELECT @MaxConsec = [MaxConsecutiveDays]
    FROM [fac].[LeaveTypes]
    WHERE [LeaveTypeId] = @LeaveTypeId
      AND [IsActive] = 1;

    IF @MaxConsec IS NULL
    BEGIN
        THROW 50022, N'Target leave type does not exist or is inactive.', 1;
    END;

    IF @TotalDays > @MaxConsec
    BEGIN
        THROW 50025, N'Requested leave duration exceeds the maximum consecutive days allowed for this leave type.', 1;
    END;

    IF @SubstituteFacultyId IS NOT NULL
    BEGIN
        IF @SubstituteFacultyId = @FacultyId
            OR NOT EXISTS (SELECT 1 FROM [fac].[FacultyProfiles] WHERE [FacultyId] = @SubstituteFacultyId AND [EmploymentStatus] = N'Active')
        BEGIN
            THROW 50027, N'Substitute faculty must be another Active faculty member.', 1;
        END;
    END;

    BEGIN TRAN;

    IF EXISTS (
        SELECT 1
        FROM [fac].[FacultyLeaveRequests] WITH (UPDLOCK, HOLDLOCK)
        WHERE [FacultyId] = @FacultyId
          AND [Status] IN (N'Pending', N'HodApproved', N'Approved')
          AND [FromDate] <= @ToDate
          AND [ToDate] >= @FromDate
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50028, N'An overlapping Pending or Approved leave request already exists for these dates.', 1;
    END;

    DECLARE @LeaveBalanceId BIGINT;
    DECLARE @Remaining DECIMAL(5, 1);

    SELECT
        @LeaveBalanceId = [LeaveBalanceId],
        @Remaining      = ([AllocatedDays] + [CarriedForwardDays] - [UsedDays] - [PendingDays])
    FROM [fac].[LeaveBalances] WITH (UPDLOCK, HOLDLOCK)
    WHERE [FacultyId] = @FacultyId
      AND [AcademicYearId] = @AcademicYearId
      AND [LeaveTypeId] = @LeaveTypeId;

    IF @LeaveBalanceId IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50023, N'Leave balance is not provisioned for this faculty, academic year, and leave type.', 1;
    END;

    IF @Remaining < @TotalDays
    BEGIN
        ROLLBACK TRAN;
        THROW 50024, N'Insufficient leave balance available for this leave type.', 1;
    END;

    UPDATE [fac].[LeaveBalances]
    SET
        [PendingDays]  = [PendingDays] + @TotalDays,
        [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [LeaveBalanceId] = @LeaveBalanceId;

    INSERT INTO [fac].[FacultyLeaveRequests]
    (
        [FacultyId],
        [AcademicYearId],
        [LeaveTypeId],
        [FromDate],
        [ToDate],
        [TotalDays],
        [IsHalfDay],
        [Reason],
        [SubstituteFacultyId],
        [Status],
        [AppliedAtUtc],
        [UpdatedAtUtc]
    )
    VALUES
    (
        @FacultyId,
        @AcademicYearId,
        @LeaveTypeId,
        @FromDate,
        @ToDate,
        @TotalDays,
        @IsHalfDay,
        @Reason,
        @SubstituteFacultyId,
        N'Pending',
        SYSUTCDATETIME(),
        SYSUTCDATETIME()
    );

    DECLARE @LeaveRequestId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    COMMIT TRAN;

    SELECT @LeaveRequestId AS [LeaveRequestId];
END;
GO
