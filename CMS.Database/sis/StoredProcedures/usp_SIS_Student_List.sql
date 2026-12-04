-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Searches and filters SIS students by enrolment number, name, program, year, section, or status (FR-STU-02).

CREATE PROCEDURE [sis].[usp_SIS_Student_List]
    @SearchTerm     NVARCHAR(150) = NULL,
    @ProgramId      BIGINT        = NULL,
    @AcademicYearId BIGINT        = NULL,
    @SectionId      BIGINT        = NULL,
    @SemesterNumber INT           = NULL,
    @Status         NVARCHAR(24)  = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @LikeTerm NVARCHAR(154) = CASE
        WHEN @SearchTerm IS NULL OR LTRIM(RTRIM(@SearchTerm)) = N'' THEN NULL
        ELSE N'%' + LTRIM(RTRIM(@SearchTerm)) + N'%'
    END;

    SELECT
        s.[StudentId],
        s.[EnrolmentNo],
        s.[RollNo],
        s.[ApaarAbcId],
        s.[UserId],
        s.[AcademicYearId],
        ay.[YearCode],
        s.[ProgramId],
        p.[ProgramCode],
        p.[ProgramName],
        s.[SectionId],
        sec.[SectionCode],
        s.[CurrentSemester],
        s.[FullName],
        s.[DateOfBirth],
        s.[Gender],
        s.[AdmissionCategory],
        s.[Email],
        s.[Mobile],
        s.[GuardianName],
        s.[GuardianMobile],
        s.[MaskedAadhaar],
        s.[City],
        s.[State],
        s.[Status],
        s.[SourceApplicationId],
        s.[IsActive],
        s.[UpdatedAtUtc]
    FROM [sis].[Students] AS s
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = s.[AcademicYearId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = s.[ProgramId]
    LEFT JOIN [mst].[Sections] AS sec ON sec.[SectionId] = s.[SectionId]
    WHERE (@ProgramId IS NULL OR s.[ProgramId] = @ProgramId)
      AND (@AcademicYearId IS NULL OR s.[AcademicYearId] = @AcademicYearId)
      AND (@SectionId IS NULL OR s.[SectionId] = @SectionId)
      AND (@SemesterNumber IS NULL OR s.[CurrentSemester] = @SemesterNumber)
      AND (@Status IS NULL OR s.[Status] = @Status)
      AND (
          @LikeTerm IS NULL
          OR s.[EnrolmentNo] LIKE @LikeTerm
          OR s.[FullName] LIKE @LikeTerm
          OR s.[Email] LIKE @LikeTerm
          OR ISNULL(s.[RollNo], N'') LIKE @LikeTerm
      )
    ORDER BY s.[EnrolmentNo] ASC;
END;
GO
