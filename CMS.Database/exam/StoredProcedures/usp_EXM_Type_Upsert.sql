-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates an Exam Type definition (FR-EXM-01).

CREATE PROCEDURE [exam].[usp_EXM_Type_Upsert]
    @ExamTypeId       BIGINT         = NULL,
    @TypeCode         NVARCHAR(24),
    @TypeName         NVARCHAR(100),
    @WeightagePercent DECIMAL(5, 2),
    @MaxMarks         DECIMAL(6, 2),
    @PassingPercent   DECIMAL(5, 2)  = 40.00
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE INTO [exam].[ExamTypes] AS target
    USING (SELECT @TypeCode AS [TypeCode]) AS src
    ON target.[TypeCode] = src.[TypeCode]
    WHEN MATCHED THEN
        UPDATE SET [TypeName] = @TypeName, [WeightagePercent] = @WeightagePercent, [MaxMarks] = @MaxMarks, [PassingPercent] = @PassingPercent, [IsActive] = 1
    WHEN NOT MATCHED THEN
        INSERT ([TypeCode], [TypeName], [WeightagePercent], [MaxMarks], [PassingPercent], [IsActive])
        VALUES (@TypeCode, @TypeName, @WeightagePercent, @MaxMarks, @PassingPercent, 1);

    SELECT TOP (1) [ExamTypeId] FROM [exam].[ExamTypes] WHERE [TypeCode] = @TypeCode;
END;
GO
