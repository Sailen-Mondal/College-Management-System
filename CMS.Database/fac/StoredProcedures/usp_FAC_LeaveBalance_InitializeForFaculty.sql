-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Provisions missing leave balance rows for a faculty member in an academic year using LeaveType defaults (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveBalance_InitializeForFaculty]
    @FacultyId      BIGINT,
    @AcademicYearId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveYearId BIGINT = @AcademicYearId;
    IF @EffectiveYearId IS NULL
    BEGIN
        SELECT TOP (1) @EffectiveYearId = [AcademicYearId]
        FROM [mst].[AcademicYears]
        WHERE [IsCurrentDefault] = 1
        ORDER BY [AcademicYearId] DESC;
    END

    IF @EffectiveYearId IS NULL
    BEGIN
        SELECT 0 AS [ProvisionedCount];
        RETURN;
    END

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
    SELECT
        @FacultyId,
        @EffectiveYearId,
        lt.[LeaveTypeId],
        lt.[DefaultAnnualQuota],
        0.0,
        0.0,
        0.0,
        SYSUTCDATETIME()
    FROM [fac].[LeaveTypes] AS lt
    WHERE lt.[IsActive] = 1
      AND NOT EXISTS (
          SELECT 1
          FROM [fac].[LeaveBalances] AS lb
          WHERE lb.[FacultyId] = @FacultyId
            AND lb.[AcademicYearId] = @EffectiveYearId
            AND lb.[LeaveTypeId] = lt.[LeaveTypeId]
      );

    SELECT @@ROWCOUNT AS [ProvisionedCount];
END;
GO
