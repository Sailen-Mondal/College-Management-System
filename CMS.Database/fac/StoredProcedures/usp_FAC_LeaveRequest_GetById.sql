-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Retrieves a single leave request with faculty, department, and leave type metadata (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveRequest_GetById]
    @LeaveRequestId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        lr.[LeaveRequestId],
        lr.[FacultyId],
        f.[EmployeeCode],
        f.[FullName] AS [FacultyName],
        f.[Email] AS [FacultyEmail],
        f.[Designation],
        f.[DepartmentId],
        d.[DepartmentCode],
        lr.[AcademicYearId],
        ay.[YearCode],
        lr.[LeaveTypeId],
        lt.[LeaveCode],
        lt.[LeaveName],
        lt.[IsPaid],
        lr.[FromDate],
        lr.[ToDate],
        lr.[TotalDays],
        lr.[IsHalfDay],
        lr.[Reason],
        lr.[SubstituteFacultyId],
        sub.[FullName] AS [SubstituteFacultyName],
        lr.[Status],
        lr.[AppliedAtUtc],
        lr.[ReviewedByUserId],
        lr.[ReviewedByRole],
        lr.[ReviewerRemarks],
        lr.[ReviewedAtUtc],
        lr.[UpdatedAtUtc]
    FROM [fac].[FacultyLeaveRequests] AS lr
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = lr.[FacultyId]
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = lr.[AcademicYearId]
    INNER JOIN [fac].[LeaveTypes] AS lt ON lt.[LeaveTypeId] = lr.[LeaveTypeId]
    LEFT JOIN [fac].[FacultyProfiles] AS sub ON sub.[FacultyId] = lr.[SubstituteFacultyId]
    WHERE lr.[LeaveRequestId] = @LeaveRequestId;
END;
GO
