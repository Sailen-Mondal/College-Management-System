-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists active and historical Admission Cycles and category seat quotas (FR-ADM-01, FR-ADM-05).

CREATE PROCEDURE [adm].[usp_ADM_Cycle_List]
    @AcademicYearId BIGINT = NULL,
    @ActiveOnly     BIT    = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        c.[CycleId],
        c.[AcademicYearId],
        ay.[YearCode],
        c.[ProgramId],
        p.[ProgramCode],
        p.[ProgramName],
        c.[CycleCode],
        c.[Title],
        c.[OpenDate],
        c.[CloseDate],
        c.[ApplicationFeeInr],
        c.[TotalIntake],
        c.[GeneralSeats],
        c.[ObcNclSeats],
        c.[ScSeats],
        c.[StSeats],
        c.[EwsSeats],
        c.[IsActive]
    FROM [adm].[AdmissionCycles] AS c
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = c.[AcademicYearId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = c.[ProgramId]
    WHERE (@AcademicYearId IS NULL OR c.[AcademicYearId] = @AcademicYearId)
      AND (@ActiveOnly IS NULL OR @ActiveOnly = 0 OR c.[IsActive] = 1)
    ORDER BY c.[OpenDate] DESC, c.[CycleCode] ASC;
END;
GO
