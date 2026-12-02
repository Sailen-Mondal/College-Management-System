-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists faculty leave balances filtered by faculty, department, and academic year (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveBalance_ListByFaculty]
    @FacultyId      BIGINT = NULL,
    @AcademicYearId BIGINT = NULL,
    @DepartmentId   BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @EffectiveYearId BIGINT = @AcademicYearId;
    IF @EffectiveYearId IS NULL
    BEGIN
        SELECT TOP (1) @EffectiveYearId = [AcademicYearId]
        FROM [mst].[AcademicYears]
        WHERE [IsCurrentDefault] = 1
        ORDER BY [AcademicYearId] DESC;
    END

    SELECT
        lb.[LeaveBalanceId],
        lb.[FacultyId],
        f.[EmployeeCode],
        f.[FullName] AS [FacultyName],
        f.[DepartmentId],
        d.[DepartmentCode],
        lb.[AcademicYearId],
        ay.[YearCode],
        lb.[LeaveTypeId],
        lt.[LeaveCode],
        lt.[LeaveName],
        lt.[IsPaid],
        lb.[AllocatedDays],
        lb.[CarriedForwardDays],
        lb.[UsedDays],
        lb.[PendingDays],
        CAST((lb.[AllocatedDays] + lb.[CarriedForwardDays] - lb.[UsedDays] - lb.[PendingDays]) AS DECIMAL(5, 1)) AS [RemainingDays],
        lb.[UpdatedAtUtc]
    FROM [fac].[LeaveBalances] AS lb
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = lb.[FacultyId]
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = lb.[AcademicYearId]
    INNER JOIN [fac].[LeaveTypes] AS lt ON lt.[LeaveTypeId] = lb.[LeaveTypeId]
    WHERE (@FacultyId IS NULL OR lb.[FacultyId] = @FacultyId)
      AND (@EffectiveYearId IS NULL OR lb.[AcademicYearId] = @EffectiveYearId)
      AND (@DepartmentId IS NULL OR f.[DepartmentId] = @DepartmentId)
    ORDER BY f.[FullName] ASC, lt.[LeaveCode] ASC;
END;
GO
