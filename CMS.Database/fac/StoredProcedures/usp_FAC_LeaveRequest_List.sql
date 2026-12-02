-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists faculty leave requests with faculty, department, academic year, status, and date filters (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveRequest_List]
    @FacultyId      BIGINT       = NULL,
    @DepartmentId   BIGINT       = NULL,
    @AcademicYearId BIGINT       = NULL,
    @Status         NVARCHAR(24) = NULL,
    @FromDate       DATE         = NULL,
    @ToDate         DATE         = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        lr.[LeaveRequestId],
        lr.[FacultyId],
        f.[EmployeeCode],
        f.[FullName] AS [FacultyName],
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
    WHERE (@FacultyId IS NULL OR lr.[FacultyId] = @FacultyId)
      AND (@DepartmentId IS NULL OR f.[DepartmentId] = @DepartmentId)
      AND (@AcademicYearId IS NULL OR lr.[AcademicYearId] = @AcademicYearId)
      AND (@Status IS NULL OR lr.[Status] = @Status)
      AND (@FromDate IS NULL OR lr.[ToDate] >= @FromDate)
      AND (@ToDate IS NULL OR lr.[FromDate] <= @ToDate)
    ORDER BY lr.[AppliedAtUtc] DESC, lr.[LeaveRequestId] DESC;
END;
GO
