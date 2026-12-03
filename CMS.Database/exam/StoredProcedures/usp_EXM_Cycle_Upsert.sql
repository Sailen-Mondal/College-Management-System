-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates an Examination Cycle (FR-EXM-01).

CREATE PROCEDURE [exam].[usp_EXM_Cycle_Upsert]
    @ExamCycleId    BIGINT        = NULL,
    @CycleCode      NVARCHAR(32),
    @CycleName      NVARCHAR(150),
    @AcademicYearId BIGINT,
    @SemesterNumber INT,
    @RegulationId   BIGINT,
    @StartDate      DATE,
    @EndDate        DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE INTO [exam].[ExamCycles] AS target
    USING (SELECT @CycleCode AS [CycleCode]) AS src
    ON target.[CycleCode] = src.[CycleCode]
    WHEN MATCHED THEN
        UPDATE SET [CycleName] = @CycleName, [AcademicYearId] = @AcademicYearId, [SemesterNumber] = @SemesterNumber, [RegulationId] = @RegulationId, [StartDate] = @StartDate, [EndDate] = @EndDate, [IsActive] = 1
    WHEN NOT MATCHED THEN
        INSERT ([CycleCode], [CycleName], [AcademicYearId], [SemesterNumber], [RegulationId], [StartDate], [EndDate], [ResultsPublished], [IsActive])
        VALUES (@CycleCode, @CycleName, @AcademicYearId, @SemesterNumber, @RegulationId, @StartDate, @EndDate, 0, 1);

    SELECT TOP (1) [ExamCycleId] FROM [exam].[ExamCycles] WHERE [CycleCode] = @CycleCode;
END;
GO
