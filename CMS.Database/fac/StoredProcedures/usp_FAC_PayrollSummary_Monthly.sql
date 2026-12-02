-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Computes monthly faculty attendance and leave summary for payroll system export (FR-FAC-05).

CREATE PROCEDURE [fac].[usp_FAC_PayrollSummary_Monthly]
    @Year         INT,
    @Month        INT,
    @DepartmentId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @MonthStart DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @MonthEnd DATE = EOMONTH(@MonthStart);
    DECLARE @TotalCalendarDays INT = DATEDIFF(DAY, @MonthStart, @MonthEnd) + 1;
    DECLARE @HolidayDays INT = 0;
    DECLARE @WorkingDays INT = 0;

    -- Compute non-Sunday holidays and working days using a DATEFIRST-independent anchor (1900-01-07 = Sunday).
    ;WITH DayOffsets AS
    (
        SELECT 0 AS [DayOffset]
        UNION ALL
        SELECT [DayOffset] + 1
        FROM DayOffsets
        WHERE [DayOffset] + 1 < @TotalCalendarDays
    ),
    CalendarDays AS
    (
        SELECT DATEADD(DAY, [DayOffset], @MonthStart) AS [CalDate]
        FROM DayOffsets
    ),
    MonthHolidays AS
    (
        SELECT DISTINCT [HolidayDate]
        FROM [mst].[Holidays]
        WHERE [IsActive] = 1
          AND [HolidayDate] BETWEEN @MonthStart AND @MonthEnd
    )
    SELECT
        @HolidayDays = ISNULL(SUM(CASE WHEN DATEDIFF(DAY, CAST('19000107' AS DATE), cd.[CalDate]) % 7 <> 0 AND mh.[HolidayDate] IS NOT NULL THEN 1 ELSE 0 END), 0),
        @WorkingDays = ISNULL(SUM(CASE WHEN DATEDIFF(DAY, CAST('19000107' AS DATE), cd.[CalDate]) % 7 <> 0 AND mh.[HolidayDate] IS NULL THEN 1 ELSE 0 END), 0)
    FROM CalendarDays AS cd
    LEFT JOIN MonthHolidays AS mh ON mh.[HolidayDate] = cd.[CalDate]
    OPTION (MAXRECURSION 64);

    ;WITH MonthLeaveAgg AS
    (
        SELECT
            lr.[FacultyId],
            SUM(
                CASE
                    WHEN lr.[Status] = N'Approved' AND lt.[IsPaid] = 1 THEN
                        CASE
                            WHEN lr.[IsHalfDay] = 1 THEN 0.5
                            ELSE CAST(DATEDIFF(DAY,
                                CASE WHEN lr.[FromDate] < @MonthStart THEN @MonthStart ELSE lr.[FromDate] END,
                                CASE WHEN lr.[ToDate] > @MonthEnd THEN @MonthEnd ELSE lr.[ToDate] END
                            ) + 1 AS DECIMAL(5, 1))
                        END
                    ELSE 0.0
                END
            ) AS [PaidLeaveDays],
            SUM(
                CASE
                    WHEN lr.[Status] = N'Approved' AND lt.[IsPaid] = 0 THEN
                        CASE
                            WHEN lr.[IsHalfDay] = 1 THEN 0.5
                            ELSE CAST(DATEDIFF(DAY,
                                CASE WHEN lr.[FromDate] < @MonthStart THEN @MonthStart ELSE lr.[FromDate] END,
                                CASE WHEN lr.[ToDate] > @MonthEnd THEN @MonthEnd ELSE lr.[ToDate] END
                            ) + 1 AS DECIMAL(5, 1))
                        END
                    ELSE 0.0
                END
            ) AS [UnpaidLeaveDays],
            SUM(
                CASE
                    WHEN lr.[Status] IN (N'Pending', N'HodApproved') THEN
                        CASE
                            WHEN lr.[IsHalfDay] = 1 THEN 0.5
                            ELSE CAST(DATEDIFF(DAY,
                                CASE WHEN lr.[FromDate] < @MonthStart THEN @MonthStart ELSE lr.[FromDate] END,
                                CASE WHEN lr.[ToDate] > @MonthEnd THEN @MonthEnd ELSE lr.[ToDate] END
                            ) + 1 AS DECIMAL(5, 1))
                        END
                    ELSE 0.0
                END
            ) AS [PendingLeaveDays]
        FROM [fac].[FacultyLeaveRequests] AS lr
        INNER JOIN [fac].[LeaveTypes] AS lt ON lt.[LeaveTypeId] = lr.[LeaveTypeId]
        WHERE lr.[FromDate] <= @MonthEnd
          AND lr.[ToDate] >= @MonthStart
          AND lr.[Status] IN (N'Pending', N'HodApproved', N'Approved')
        GROUP BY lr.[FacultyId]
    )
    SELECT
        f.[FacultyId],
        f.[EmployeeCode],
        f.[FullName] AS [FacultyName],
        d.[DepartmentCode],
        f.[Designation],
        f.[EmploymentType],
        @MonthStart AS [MonthStart],
        @MonthEnd AS [MonthEnd],
        @TotalCalendarDays AS [TotalCalendarDays],
        @HolidayDays AS [HolidayDays],
        @WorkingDays AS [WorkingDays],
        CAST(ISNULL(mla.[PaidLeaveDays], 0.0) AS DECIMAL(5, 1)) AS [PaidLeaveDays],
        CAST(ISNULL(mla.[UnpaidLeaveDays], 0.0) AS DECIMAL(5, 1)) AS [UnpaidLeaveDays],
        CAST(ISNULL(mla.[PendingLeaveDays], 0.0) AS DECIMAL(5, 1)) AS [PendingLeaveDays],
        CAST(
            CASE
                WHEN (@TotalCalendarDays - ISNULL(mla.[UnpaidLeaveDays], 0.0)) >= 0
                THEN (@TotalCalendarDays - ISNULL(mla.[UnpaidLeaveDays], 0.0))
                ELSE 0.0
            END AS DECIMAL(5, 1)
        ) AS [PayableDays]
    FROM [fac].[FacultyProfiles] AS f
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    LEFT JOIN MonthLeaveAgg AS mla ON mla.[FacultyId] = f.[FacultyId]
    WHERE f.[EmploymentStatus] IN (N'Active', N'OnLeave', N'Sabbatical')
      AND (@DepartmentId IS NULL OR f.[DepartmentId] = @DepartmentId)
    ORDER BY d.[DepartmentCode] ASC, f.[EmployeeCode] ASC;
END;
GO
