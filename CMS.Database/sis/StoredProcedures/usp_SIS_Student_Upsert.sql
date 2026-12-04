-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a student SIS profile with masked Aadhaar and APAAR/ABC ID (FR-STU-01).

CREATE PROCEDURE [sis].[usp_SIS_Student_Upsert]
    @StudentId         BIGINT        = NULL,
    @EnrolmentNo       NVARCHAR(32),
    @RollNo            NVARCHAR(32)  = NULL,
    @ApaarAbcId        NVARCHAR(12)  = NULL,
    @UserId            BIGINT        = NULL,
    @AcademicYearId    BIGINT,
    @ProgramId         BIGINT,
    @SectionId         BIGINT        = NULL,
    @CurrentSemester   INT           = 1,
    @FullName          NVARCHAR(150),
    @DateOfBirth       DATE,
    @Gender            NVARCHAR(16),
    @AdmissionCategory NVARCHAR(24)  = N'General',
    @Email             NVARCHAR(256),
    @Mobile            NVARCHAR(20),
    @GuardianName      NVARCHAR(150) = NULL,
    @GuardianMobile    NVARCHAR(20)  = NULL,
    @MaskedAadhaar     NVARCHAR(20)  = NULL,
    @AadhaarHashHex    NVARCHAR(64)  = NULL,
    @AddressLine       NVARCHAR(250) = NULL,
    @City              NVARCHAR(80)  = NULL,
    @State             NVARCHAR(80)  = NULL,
    @Status            NVARCHAR(24)  = N'Active'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@StudentId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [sis].[Students]
        SET
            [EnrolmentNo]       = @EnrolmentNo,
            [RollNo]            = @RollNo,
            [ApaarAbcId]        = @ApaarAbcId,
            [UserId]            = @UserId,
            [AcademicYearId]    = @AcademicYearId,
            [ProgramId]         = @ProgramId,
            [SectionId]         = @SectionId,
            [CurrentSemester]   = @CurrentSemester,
            [FullName]          = @FullName,
            [DateOfBirth]       = @DateOfBirth,
            [Gender]            = @Gender,
            [AdmissionCategory] = @AdmissionCategory,
            [Email]             = @Email,
            [Mobile]            = @Mobile,
            [GuardianName]      = @GuardianName,
            [GuardianMobile]    = @GuardianMobile,
            [MaskedAadhaar]     = ISNULL(@MaskedAadhaar, [MaskedAadhaar]),
            [AadhaarHashHex]    = ISNULL(@AadhaarHashHex, [AadhaarHashHex]),
            [AddressLine]       = @AddressLine,
            [City]              = @City,
            [State]             = @State,
            [Status]            = @Status,
            [UpdatedAtUtc]      = SYSUTCDATETIME()
        WHERE [StudentId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [StudentId]
        FROM [sis].[Students]
        WHERE [EnrolmentNo] = @EnrolmentNo;

        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [sis].[Students]
            SET
                [RollNo]          = @RollNo,
                [ApaarAbcId]      = @ApaarAbcId,
                [AcademicYearId]  = @AcademicYearId,
                [ProgramId]       = @ProgramId,
                [SectionId]       = @SectionId,
                [CurrentSemester] = @CurrentSemester,
                [FullName]        = @FullName,
                [Email]           = @Email,
                [Mobile]          = @Mobile,
                [City]            = @City,
                [State]           = @State,
                [Status]          = @Status,
                [UpdatedAtUtc]    = SYSUTCDATETIME()
            WHERE [StudentId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [sis].[Students]
            (
                [EnrolmentNo], [RollNo], [ApaarAbcId], [UserId], [AcademicYearId], [ProgramId], [SectionId],
                [CurrentSemester], [FullName], [DateOfBirth], [Gender], [AdmissionCategory], [Email], [Mobile],
                [GuardianName], [GuardianMobile], [MaskedAadhaar], [AadhaarHashHex], [AddressLine], [City], [State], [Status]
            )
            VALUES
            (
                @EnrolmentNo, @RollNo, @ApaarAbcId, @UserId, @AcademicYearId, @ProgramId, @SectionId,
                @CurrentSemester, @FullName, @DateOfBirth, @Gender, @AdmissionCategory, @Email, @Mobile,
                @GuardianName, @GuardianMobile, @MaskedAadhaar, @AadhaarHashHex, @AddressLine, @City, @State, @Status
            );
            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [StudentId];
END;
GO
