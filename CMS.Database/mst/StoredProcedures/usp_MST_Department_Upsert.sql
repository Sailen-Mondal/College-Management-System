-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Inserts or updates a department by ID or unique DepartmentCode (FR-MST-02, FR-MST-05).

CREATE PROCEDURE [mst].[usp_MST_Department_Upsert]
    @DepartmentId   BIGINT        = NULL,
    @DepartmentCode NVARCHAR(32),
    @DepartmentName NVARCHAR(150),
    @ShortName      NVARCHAR(32)  = NULL,
    @IsAcademic     BIT           = 1,
    @IsActive       BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @TargetId BIGINT = @DepartmentId;
    IF @TargetId IS NULL
    BEGIN
        SELECT @TargetId = [DepartmentId]
        FROM [mst].[Departments]
        WHERE [DepartmentCode] = @DepartmentCode;
    END

    IF @TargetId IS NULL
    BEGIN
        INSERT INTO [mst].[Departments]
        (
            [DepartmentCode],
            [DepartmentName],
            [ShortName],
            [IsAcademic],
            [IsActive],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @DepartmentCode,
            @DepartmentName,
            @ShortName,
            @IsAcademic,
            @IsActive,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @TargetId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [mst].[Departments]
        SET
            [DepartmentCode] = @DepartmentCode,
            [DepartmentName] = @DepartmentName,
            [ShortName]      = @ShortName,
            [IsAcademic]     = @IsAcademic,
            [IsActive]       = @IsActive,
            [UpdatedAtUtc]   = SYSUTCDATETIME()
        WHERE [DepartmentId] = @TargetId;
    END

    SELECT @TargetId AS [DepartmentId];
END;
GO
