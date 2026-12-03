-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts or updates a Library bibliographic book catalogue record (FR-LIB-01).

CREATE PROCEDURE [lib].[usp_LIB_Book_Upsert]
    @BookId             BIGINT         = NULL,
    @ISBN13             NVARCHAR(20),
    @Title              NVARCHAR(250),
    @Authors            NVARCHAR(250),
    @Publisher          NVARCHAR(150)  = NULL,
    @PublicationYear    INT            = NULL,
    @Category           NVARCHAR(80),
    @DepartmentId       BIGINT         = NULL,
    @ShelfLocation      NVARCHAR(64)   = N'GEN-RACK-01',
    @ReplacementCostInr DECIMAL(10, 2) = 500.00,
    @IsActive           BIT            = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveBookId BIGINT = ISNULL(@BookId, 0);

    IF @EffectiveBookId > 0
    BEGIN
        UPDATE [lib].[Books]
        SET
            [ISBN13]             = @ISBN13,
            [Title]              = @Title,
            [Authors]            = @Authors,
            [Publisher]          = @Publisher,
            [PublicationYear]    = @PublicationYear,
            [Category]           = @Category,
            [DepartmentId]       = @DepartmentId,
            [ShelfLocation]      = @ShelfLocation,
            [ReplacementCostInr] = @ReplacementCostInr,
            [IsActive]           = @IsActive,
            [UpdatedAtUtc]       = SYSUTCDATETIME()
        WHERE [BookId] = @EffectiveBookId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveBookId = [BookId]
        FROM [lib].[Books]
        WHERE [ISBN13] = @ISBN13;

        IF @EffectiveBookId IS NOT NULL AND @EffectiveBookId > 0
        BEGIN
            UPDATE [lib].[Books]
            SET
                [Title]              = @Title,
                [Authors]            = @Authors,
                [Publisher]          = @Publisher,
                [PublicationYear]    = @PublicationYear,
                [Category]           = @Category,
                [DepartmentId]       = @DepartmentId,
                [ShelfLocation]      = @ShelfLocation,
                [ReplacementCostInr] = @ReplacementCostInr,
                [IsActive]           = @IsActive,
                [UpdatedAtUtc]       = SYSUTCDATETIME()
            WHERE [BookId] = @EffectiveBookId;
        END
        ELSE
        BEGIN
            INSERT INTO [lib].[Books]
            (
                [ISBN13], [Title], [Authors], [Publisher], [PublicationYear],
                [Category], [DepartmentId], [ShelfLocation], [ReplacementCostInr], [IsActive]
            )
            VALUES
            (
                @ISBN13, @Title, @Authors, @Publisher, @PublicationYear,
                @Category, @DepartmentId, @ShelfLocation, @ReplacementCostInr, @IsActive
            );

            SET @EffectiveBookId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveBookId AS [BookId];
END;
GO
