-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Computes weekly teaching workload hours and utilization status per faculty for an academic year (FR-FAC-04).

CREATE PROCEDURE [fac].[usp_FAC_Workload_Report]
    @AcademicYearId BIGINT = NULL,
    @DepartmentId   BIGINT = NULL,
    @SemesterNumber INT    = NULL,
    @FacultyId      BIGINT = NULL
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
        f.[FacultyId],
        f.[EmployeeCode],
        f.[FullName] AS [FacultyName],
        f.[Designation],
        f.[DepartmentId],
        d.[DepartmentCode],
        d.[DepartmentName],
        ISNULL(@EffectiveYearId, 0) AS [AcademicYearId],
        ISNULL(ay.[YearCode], N'-') AS [YearCode],
        f.[MaxWeeklyHours],
        COUNT(DISTINCT sa.[CourseId]) AS [AllocatedCoursesCount],
        COUNT(DISTINCT sa.[SectionId]) AS [AllocatedSectionsCount],
        CAST(ISNULL(SUM(CASE WHEN c.[CourseType] = N'Lab' THEN 0.0 ELSE sa.[WeeklyHours] END), 0.0) AS DECIMAL(6, 1)) AS [TheoryHoursPerWeek],
        CAST(ISNULL(SUM(CASE WHEN c.[CourseType] = N'Lab' THEN sa.[WeeklyHours] ELSE 0.0 END), 0.0) AS DECIMAL(6, 1)) AS [LabHoursPerWeek],
        CAST(ISNULL(SUM(sa.[WeeklyHours]), 0.0) AS DECIMAL(6, 1)) AS [TotalWeeklyHours],
        CAST(
            CASE
                WHEN f.[MaxWeeklyHours] <= 0 THEN 0.0
                ELSE ROUND((ISNULL(SUM(sa.[WeeklyHours]), 0.0) * 100.0) / f.[MaxWeeklyHours], 2)
            END AS DECIMAL(6, 2)
        ) AS [UtilizationPercent],
        CASE
            WHEN ISNULL(SUM(sa.[WeeklyHours]), 0.0) > f.[MaxWeeklyHours] THEN N'Overloaded'
            WHEN f.[MaxWeeklyHours] > 0 AND ((ISNULL(SUM(sa.[WeeklyHours]), 0.0) * 100.0) / f.[MaxWeeklyHours]) >= 60.0 THEN N'Optimal'
            ELSE N'Underloaded'
        END AS [WorkloadStatus]
    FROM [fac].[FacultyProfiles] AS f
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    LEFT JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = @EffectiveYearId
    LEFT JOIN [fac].[SubjectAllocations] AS sa
        ON sa.[FacultyId] = f.[FacultyId]
       AND sa.[IsActive] = 1
       AND (@EffectiveYearId IS NULL OR sa.[AcademicYearId] = @EffectiveYearId)
       AND (@SemesterNumber IS NULL OR sa.[SemesterNumber] = @SemesterNumber)
    LEFT JOIN [mst].[Courses] AS c ON c.[CourseId] = sa.[CourseId]
    WHERE f.[EmploymentStatus] = N'Active'
      AND (@DepartmentId IS NULL OR f.[DepartmentId] = @DepartmentId)
      AND (@FacultyId IS NULL OR f.[FacultyId] = @FacultyId)
    GROUP BY
        f.[FacultyId],
        f.[EmployeeCode],
        f.[FullName],
        f.[Designation],
        f.[DepartmentId],
        d.[DepartmentCode],
        d.[DepartmentName],
        ay.[YearCode],
        f.[MaxWeeklyHours]
    ORDER BY d.[DepartmentCode] ASC, [TotalWeeklyHours] DESC, f.[FullName] ASC;
END;
GO
