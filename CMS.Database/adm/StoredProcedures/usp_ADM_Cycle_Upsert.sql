-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates an Admission Cycle configuration (FR-ADM-01, FR-ADM-05).

CREATE PROCEDURE [adm].[usp_ADM_Cycle_Upsert]
    @CycleId           BIGINT         = NULL,
    @AcademicYearId    BIGINT,
    @ProgramId         BIGINT,
    @CycleCode         NVARCHAR(32),
    @Title             NVARCHAR(150),
    @OpenDate          DATE,
    @CloseDate         DATE,
    @ApplicationFeeInr DECIMAL(10, 2) = 500.00,
    @TotalIntake       INT,
    @GeneralSeats      INT,
    @ObcNclSeats       INT,
    @ScSeats           INT,
    @StSeats           INT,
    @EwsSeats          INT,
    @IsActive          BIT            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@CycleId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [adm].[AdmissionCycles]
        SET
            [AcademicYearId]    = @AcademicYearId,
            [ProgramId]         = @ProgramId,
            [CycleCode]         = @CycleCode,
            [Title]             = @Title,
            [OpenDate]          = @OpenDate,
            [CloseDate]         = @CloseDate,
            [ApplicationFeeInr] = @ApplicationFeeInr,
            [TotalIntake]       = @TotalIntake,
            [GeneralSeats]      = @GeneralSeats,
            [ObcNclSeats]       = @ObcNclSeats,
            [ScSeats]           = @ScSeats,
            [StSeats]           = @StSeats,
            [EwsSeats]          = @EwsSeats,
            [IsActive]          = @IsActive,
            [UpdatedAtUtc]      = SYSUTCDATETIME()
        WHERE [CycleId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [CycleId] FROM [adm].[AdmissionCycles] WHERE [CycleCode] = @CycleCode;
        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [adm].[AdmissionCycles]
            SET [Title] = @Title, [OpenDate] = @OpenDate, [CloseDate] = @CloseDate, [TotalIntake] = @TotalIntake, [GeneralSeats] = @GeneralSeats, [ObcNclSeats] = @ObcNclSeats, [ScSeats] = @ScSeats, [StSeats] = @StSeats, [EwsSeats] = @EwsSeats, [IsActive] = @IsActive, [UpdatedAtUtc] = SYSUTCDATETIME()
            WHERE [CycleId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [adm].[AdmissionCycles]
            ([AcademicYearId], [ProgramId], [CycleCode], [Title], [OpenDate], [CloseDate], [ApplicationFeeInr], [TotalIntake], [GeneralSeats], [ObcNclSeats], [ScSeats], [StSeats], [EwsSeats], [IsActive])
            VALUES
            (@AcademicYearId, @ProgramId, @CycleCode, @Title, @OpenDate, @CloseDate, @ApplicationFeeInr, @TotalIntake, @GeneralSeats, @ObcNclSeats, @ScSeats, @StSeats, @EwsSeats, @IsActive);
            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [CycleId];
END;
GO
