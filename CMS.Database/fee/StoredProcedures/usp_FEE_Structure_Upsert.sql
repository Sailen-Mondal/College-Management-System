-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a Fee Structure item (FR-FEE-01).

CREATE PROCEDURE [fee].[usp_FEE_Structure_Upsert]
    @StructureId         BIGINT         = NULL,
    @AcademicYearId      BIGINT,
    @ProgramId           BIGINT,
    @SemesterNumber      INT,
    @FeeCategory         NVARCHAR(32),
    @FeeHeadCode         NVARCHAR(32),
    @FeeHeadName         NVARCHAR(150),
    @AmountInr           DECIMAL(12, 2),
    @InstallmentsAllowed INT            = 1,
    @DueDate             DATE,
    @LateFinePerDayInr   DECIMAL(8, 2)  = 25.00,
    @IsActive            BIT            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE INTO [fee].[FeeStructures] AS target
    USING (SELECT @AcademicYearId AS [AcademicYearId], @ProgramId AS [ProgramId], @SemesterNumber AS [SemesterNumber], @FeeHeadCode AS [FeeHeadCode]) AS src
    ON target.[AcademicYearId] = src.[AcademicYearId] AND target.[ProgramId] = src.[ProgramId] AND target.[SemesterNumber] = src.[SemesterNumber] AND target.[FeeHeadCode] = src.[FeeHeadCode]
    WHEN MATCHED THEN
        UPDATE SET [FeeCategory] = @FeeCategory, [FeeHeadName] = @FeeHeadName, [AmountInr] = @AmountInr, [InstallmentsAllowed] = @InstallmentsAllowed, [DueDate] = @DueDate, [LateFinePerDayInr] = @LateFinePerDayInr, [IsActive] = @IsActive, [UpdatedAtUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN
        INSERT ([AcademicYearId], [ProgramId], [SemesterNumber], [FeeCategory], [FeeHeadCode], [FeeHeadName], [AmountInr], [InstallmentsAllowed], [DueDate], [LateFinePerDayInr], [IsActive])
        VALUES (@AcademicYearId, @ProgramId, @SemesterNumber, @FeeCategory, @FeeHeadCode, @FeeHeadName, @AmountInr, @InstallmentsAllowed, @DueDate, @LateFinePerDayInr, @IsActive);

    SELECT TOP (1) [StructureId]
    FROM [fee].[FeeStructures]
    WHERE [AcademicYearId] = @AcademicYearId AND [ProgramId] = @ProgramId AND [SemesterNumber] = @SemesterNumber AND [FeeHeadCode] = @FeeHeadCode;
END;
GO
