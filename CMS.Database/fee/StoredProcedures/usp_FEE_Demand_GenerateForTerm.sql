-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Generates term fee demands idempotently for active SIS students from configured fee structures (FR-FEE-02).

CREATE PROCEDURE [fee].[usp_FEE_Demand_GenerateForTerm]
    @AcademicYearId BIGINT,
    @ProgramId      BIGINT,
    @SemesterNumber INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [fee].[StudentFeeDemands]
    (
        [DemandNo], [AcademicYearId], [SemesterNumber], [StudentId], [EnrolmentNo], [StudentName],
        [FeeCategory], [FeeHeadCode], [SourceModule], [SourceRecordId], [Description], [AmountInr], [DueDate], [DemandStatus]
    )
    SELECT
        N'DEM-' + REPLACE(fs.[FeeHeadCode], N' ', N'') + N'-' + CAST(@SemesterNumber AS NVARCHAR(4)) + N'-' + CAST(s.[StudentId] AS NVARCHAR(12)),
        @AcademicYearId,
        @SemesterNumber,
        s.[StudentId],
        s.[EnrolmentNo],
        s.[FullName],
        fs.[FeeCategory],
        fs.[FeeHeadCode],
        N'Structure',
        fs.[StructureId],
        fs.[FeeHeadName] + N' (Sem ' + CAST(@SemesterNumber AS NVARCHAR(4)) + N')',
        fs.[AmountInr],
        fs.[DueDate],
        N'Pending'
    FROM [sis].[Students] AS s
    INNER JOIN [fee].[FeeStructures] AS fs
        ON fs.[AcademicYearId] = @AcademicYearId
       AND fs.[ProgramId] = @ProgramId
       AND fs.[SemesterNumber] = @SemesterNumber
       AND fs.[IsActive] = 1
    WHERE s.[AcademicYearId] = @AcademicYearId
      AND s.[ProgramId] = @ProgramId
      AND s.[CurrentSemester] = @SemesterNumber
      AND s.[Status] = N'Active'
      AND NOT EXISTS
      (
          SELECT 1
          FROM [fee].[StudentFeeDemands] AS d
          WHERE d.[AcademicYearId] = @AcademicYearId
            AND d.[SemesterNumber] = @SemesterNumber
            AND d.[StudentId] = s.[StudentId]
            AND d.[FeeHeadCode] = fs.[FeeHeadCode]
            AND d.[SourceModule] = N'Structure'
      );

    SELECT @@ROWCOUNT AS [GeneratedCount];
END;
GO
