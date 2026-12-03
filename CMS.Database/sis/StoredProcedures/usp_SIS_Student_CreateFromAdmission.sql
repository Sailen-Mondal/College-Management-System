-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Auto-enrols an admitted applicant into SIS with a generated unique EnrolmentNo (FR-ADM-06, v0.3 contract).

CREATE PROCEDURE [sis].[usp_SIS_Student_CreateFromAdmission]
    @ApplicationId     BIGINT,
    @AcademicYearId    BIGINT,
    @ProgramId         BIGINT,
    @SectionId         BIGINT        = NULL,
    @SemesterNumber    INT           = 1,
    @FullName          NVARCHAR(150),
    @DateOfBirth       DATE,
    @Gender            NVARCHAR(16),
    @AdmissionCategory NVARCHAR(24),
    @Email             NVARCHAR(256),
    @Mobile            NVARCHAR(20),
    @GuardianName      NVARCHAR(150) = NULL,
    @GuardianMobile    NVARCHAR(20)  = NULL,
    @AddressLine       NVARCHAR(250) = NULL,
    @City              NVARCHAR(80)  = NULL,
    @State             NVARCHAR(80)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ExistingStudentId BIGINT;
    DECLARE @ExistingEnrolment NVARCHAR(32);

    BEGIN TRAN;

    SELECT TOP (1)
        @ExistingStudentId = [StudentId],
        @ExistingEnrolment = [EnrolmentNo]
    FROM [sis].[Students] WITH (UPDLOCK, HOLDLOCK)
    WHERE [SourceApplicationId] = @ApplicationId;

    IF @ExistingStudentId IS NOT NULL
    BEGIN
        COMMIT TRAN;
        SELECT @ExistingStudentId AS [StudentId], @ExistingEnrolment AS [EnrolmentNo], CAST(0 AS BIT) AS [CreatedNew];
        RETURN;
    END

    DECLARE @ProgCode NVARCHAR(16) = ISNULL((SELECT TOP (1) REPLACE([ProgramCode], N'-', N'') FROM [mst].[Programs] WHERE [ProgramId] = @ProgramId), N'GEN');
    DECLARE @Prefix NVARCHAR(16) = N'VITM26' + LEFT(@ProgCode, 6);
    DECLARE @NextSeq INT = (SELECT ISNULL(COUNT(*), 0) + 101 FROM [sis].[Students] WHERE [ProgramId] = @ProgramId);
    DECLARE @NewEnrolment NVARCHAR(32) = @Prefix + RIGHT(N'000' + CAST(@NextSeq AS NVARCHAR(8)), 3);

    WHILE EXISTS (SELECT 1 FROM [sis].[Students] WHERE [EnrolmentNo] = @NewEnrolment)
    BEGIN
        SET @NextSeq = @NextSeq + 1;
        SET @NewEnrolment = @Prefix + RIGHT(N'000' + CAST(@NextSeq AS NVARCHAR(8)), 3);
    END

    IF @SectionId IS NULL
    BEGIN
        SELECT TOP (1) @SectionId = [SectionId]
        FROM [mst].[Sections]
        WHERE [ProgramId] = @ProgramId AND [AcademicYearId] = @AcademicYearId AND [SemesterNumber] = @SemesterNumber AND [IsActive] = 1
        ORDER BY [SectionCode] ASC;
    END

    INSERT INTO [sis].[Students]
    (
        [EnrolmentNo], [RollNo], [AcademicYearId], [ProgramId], [SectionId], [CurrentSemester],
        [FullName], [DateOfBirth], [Gender], [AdmissionCategory], [Email], [Mobile],
        [GuardianName], [GuardianMobile], [AddressLine], [City], [State], [Status], [SourceApplicationId]
    )
    VALUES
    (
        @NewEnrolment, @NewEnrolment, @AcademicYearId, @ProgramId, @SectionId, @SemesterNumber,
        @FullName, @DateOfBirth, @Gender, @AdmissionCategory, @Email, @Mobile,
        @GuardianName, @GuardianMobile, @AddressLine, @City, @State, N'Active', @ApplicationId
    );

    DECLARE @StudentId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    COMMIT TRAN;

    SELECT @StudentId AS [StudentId], @NewEnrolment AS [EnrolmentNo], CAST(1 AS BIT) AS [CreatedNew];
END;
GO
