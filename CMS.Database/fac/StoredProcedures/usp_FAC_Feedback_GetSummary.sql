-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Aggregates anonymous student feedback ratings per faculty and subject (FR-FAC-06).

CREATE PROCEDURE [fac].[usp_FAC_Feedback_GetSummary]
    @FacultyId      BIGINT = NULL,
    @DepartmentId   BIGINT = NULL,
    @AcademicYearId BIGINT = NULL,
    @CourseId       BIGINT = NULL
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
        ff.[FacultyId],
        f.[EmployeeCode],
        f.[FullName] AS [FacultyName],
        d.[DepartmentCode],
        ff.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        ff.[AcademicYearId],
        ay.[YearCode],
        ff.[SemesterNumber],
        COUNT(*) AS [ResponseCount],
        CAST(AVG(CAST(ff.[TeachingClarityRating] AS DECIMAL(5, 2))) AS DECIMAL(4, 2)) AS [AvgTeachingClarity],
        CAST(AVG(CAST(ff.[PunctualityRating] AS DECIMAL(5, 2))) AS DECIMAL(4, 2)) AS [AvgPunctuality],
        CAST(AVG(CAST(ff.[SubjectKnowledgeRating] AS DECIMAL(5, 2))) AS DECIMAL(4, 2)) AS [AvgSubjectKnowledge],
        CAST(AVG(CAST(ff.[InteractionRating] AS DECIMAL(5, 2))) AS DECIMAL(4, 2)) AS [AvgInteraction],
        CAST(AVG(ff.[OverallRating]) AS DECIMAL(4, 2)) AS [OverallAverageRating]
    FROM [fac].[FacultyFeedback] AS ff
    INNER JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = ff.[FacultyId]
    INNER JOIN [mst].[Departments] AS d ON d.[DepartmentId] = f.[DepartmentId]
    INNER JOIN [mst].[Courses] AS c ON c.[CourseId] = ff.[CourseId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = ff.[AcademicYearId]
    WHERE (@FacultyId IS NULL OR ff.[FacultyId] = @FacultyId)
      AND (@DepartmentId IS NULL OR f.[DepartmentId] = @DepartmentId)
      AND (@EffectiveYearId IS NULL OR ff.[AcademicYearId] = @EffectiveYearId)
      AND (@CourseId IS NULL OR ff.[CourseId] = @CourseId)
    GROUP BY
        ff.[FacultyId],
        f.[EmployeeCode],
        f.[FullName],
        d.[DepartmentCode],
        ff.[CourseId],
        c.[CourseCode],
        c.[CourseTitle],
        ff.[AcademicYearId],
        ay.[YearCode],
        ff.[SemesterNumber]
    ORDER BY d.[DepartmentCode] ASC, f.[FullName] ASC, c.[CourseCode] ASC;
END;
GO
