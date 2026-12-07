-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Retrieves a single SIS student profile by StudentId or EnrolmentNo (FR-STU-01, FR-STU-06).

CREATE PROCEDURE [sis].[usp_SIS_Student_GetById]
    @StudentId   BIGINT       = NULL,
    @EnrolmentNo NVARCHAR(32) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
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
    WHERE (@StudentId IS NOT NULL AND s.[StudentId] = @StudentId)
       OR (@StudentId IS NULL AND @EnrolmentNo IS NOT NULL AND s.[EnrolmentNo] = @EnrolmentNo);
END;
GO
