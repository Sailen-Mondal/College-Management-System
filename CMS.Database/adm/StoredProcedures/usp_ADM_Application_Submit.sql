-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Submits a new public online admission application generating an ApplicationNo (FR-ADM-01).

CREATE PROCEDURE [adm].[usp_ADM_Application_Submit]
    @CycleId        BIGINT,
    @FullName       NVARCHAR(150),
    @DateOfBirth    DATE,
    @Gender         NVARCHAR(16),
    @Category       NVARCHAR(24)  = N'General',
    @IsPwD          BIT           = 0,
    @Email          NVARCHAR(256),
    @Mobile         NVARCHAR(20),
    @GuardianName   NVARCHAR(150) = NULL,
    @GuardianMobile NVARCHAR(20)  = NULL,
    @AddressLine    NVARCHAR(250) = NULL,
    @City           NVARCHAR(80)  = NULL,
    @State          NVARCHAR(80)  = NULL,
    @TwelfthPercent DECIMAL(5, 2),
    @EntranceScore  DECIMAL(6, 2) = 0.00
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcademicYearId BIGINT;
    DECLARE @ProgramId BIGINT;
    DECLARE @CycleActive BIT;

    SELECT TOP (1)
        @AcademicYearId = [AcademicYearId],
        @ProgramId      = [ProgramId],
        @CycleActive    = [IsActive]
    FROM [adm].[AdmissionCycles]
    WHERE [CycleId] = @CycleId;

    IF @AcademicYearId IS NULL OR @CycleActive = 0
    BEGIN
        SELECT -1 AS [ResultCode], N'Admission cycle not found or closed.' AS [ResultMessage], CAST(NULL AS BIGINT) AS [ApplicationId], CAST(NULL AS NVARCHAR(32)) AS [ApplicationNo];
        RETURN;
    END

    DECLARE @MeritScore DECIMAL(7, 2) = CAST(ROUND((@EntranceScore * 0.60) + (@TwelfthPercent * 0.40), 2) AS DECIMAL(7, 2));
    DECLARE @NextSeq INT = (SELECT ISNULL(COUNT(*), 0) + 1 FROM [adm].[Applications] WHERE [CycleId] = @CycleId);
    DECLARE @AppNo NVARCHAR(32) = N'ADM26-' + RIGHT(N'000' + CAST(@CycleId AS NVARCHAR(8)), 3) + N'-' + RIGHT(N'0000' + CAST(@NextSeq AS NVARCHAR(8)), 4);

    WHILE EXISTS (SELECT 1 FROM [adm].[Applications] WHERE [ApplicationNo] = @AppNo)
    BEGIN
        SET @NextSeq = @NextSeq + 1;
        SET @AppNo = N'ADM26-' + RIGHT(N'000' + CAST(@CycleId AS NVARCHAR(8)), 3) + N'-' + RIGHT(N'0000' + CAST(@NextSeq AS NVARCHAR(8)), 4);
    END

    BEGIN TRAN;

    INSERT INTO [adm].[Applications]
    (
        [ApplicationNo], [CycleId], [ProgramId], [AcademicYearId], [FullName], [DateOfBirth], [Gender],
        [Category], [IsPwD], [Email], [Mobile], [GuardianName], [GuardianMobile], [AddressLine], [City], [State],
        [TwelfthPercent], [EntranceScore], [MeritIndexScore], [PaymentStatus], [ScrutinyStatus]
    )
    VALUES
    (
        @AppNo, @CycleId, @ProgramId, @AcademicYearId, @FullName, @DateOfBirth, @Gender,
        @Category, @IsPwD, @Email, @Mobile, @GuardianName, @GuardianMobile, @AddressLine, @City, @State,
        @TwelfthPercent, @EntranceScore, @MeritScore, N'Pending', N'Submitted'
    );

    DECLARE @AppId BIGINT = CAST(SCOPE_IDENTITY() AS BIGINT);

    INSERT INTO [adm].[ApplicationStageLogs] ([ApplicationId], [FromStatus], [ToStatus], [Remarks])
    VALUES (@AppId, NULL, N'Submitted', N'Online application submitted.');

    COMMIT TRAN;

    SELECT 0 AS [ResultCode], N'Application submitted.' AS [ResultMessage], @AppId AS [ApplicationId], @AppNo AS [ApplicationNo];
END;
GO
