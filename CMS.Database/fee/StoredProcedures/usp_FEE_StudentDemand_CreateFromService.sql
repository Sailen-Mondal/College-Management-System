-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Sprint 4 IFeeDemandIssuer contract allowing Library and Hostel/Transport to post student fee demands (v0.5 contract).

CREATE PROCEDURE [fee].[usp_FEE_StudentDemand_CreateFromService]
    @StudentId      BIGINT,
    @AcademicYearId BIGINT,
    @SemesterNumber INT            = 1,
    @SourceModule   NVARCHAR(32),
    @SourceRecordId BIGINT,
    @FeeHeadCode    NVARCHAR(32),
    @Description    NVARCHAR(250),
    @AmountInr      DECIMAL(12, 2),
    @DueDate        DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ExistingId BIGINT;
    DECLARE @ExistingNo NVARCHAR(40);

    SELECT TOP (1)
        @ExistingId = [DemandId],
        @ExistingNo = [DemandNo]
    FROM [fee].[StudentFeeDemands]
    WHERE [SourceModule] = @SourceModule AND [SourceRecordId] = @SourceRecordId AND [StudentId] = @StudentId;

    IF @ExistingId IS NOT NULL
    BEGIN
        SELECT @ExistingId AS [DemandId], @ExistingNo AS [DemandNo];
        RETURN;
    END

    DECLARE @EnrolmentNo NVARCHAR(32) = ISNULL((SELECT TOP (1) [EnrolmentNo] FROM [sis].[Students] WHERE [StudentId] = @StudentId), N'STU-' + CAST(@StudentId AS NVARCHAR(12)));
    DECLARE @StudentName NVARCHAR(150) = ISNULL((SELECT TOP (1) [FullName] FROM [sis].[Students] WHERE [StudentId] = @StudentId), N'Student');
    DECLARE @Cat NVARCHAR(32) = CASE
        WHEN @SourceModule = N'Hostel' THEN N'Hostel'
        WHEN @SourceModule = N'Transport' THEN N'Transport'
        WHEN @SourceModule = N'Library' THEN N'Library'
        ELSE N'Misc'
    END;
    DECLARE @DemandNo NVARCHAR(40) = N'DEM-' + UPPER(LEFT(@SourceModule, 3)) + N'-' + CAST(@SourceRecordId AS NVARCHAR(12)) + N'-' + RIGHT(CAST(ABS(CHECKSUM(NEWID())) AS NVARCHAR(10)), 4);

    INSERT INTO [fee].[StudentFeeDemands]
    (
        [DemandNo], [AcademicYearId], [SemesterNumber], [StudentId], [EnrolmentNo], [StudentName],
        [FeeCategory], [FeeHeadCode], [SourceModule], [SourceRecordId], [Description], [AmountInr], [DueDate], [DemandStatus]
    )
    VALUES
    (
        @DemandNo, @AcademicYearId, @SemesterNumber, @StudentId, @EnrolmentNo, @StudentName,
        @Cat, @FeeHeadCode, @SourceModule, @SourceRecordId, @Description, @AmountInr, @DueDate, N'Pending'
    );

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [DemandId], @DemandNo AS [DemandNo];
END;
GO
