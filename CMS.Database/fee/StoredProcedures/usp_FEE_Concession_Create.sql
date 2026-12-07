-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates a pending fee concession request against a student demand (FR-FEE-03).

CREATE PROCEDURE [fee].[usp_FEE_Concession_Create]
    @DemandId       BIGINT,
    @ConcessionType NVARCHAR(32),
    @AmountInr      DECIMAL(12, 2),
    @Reason         NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @StudentId BIGINT = (SELECT [StudentId] FROM [fee].[StudentFeeDemands] WHERE [DemandId] = @DemandId);
    IF @StudentId IS NULL
    BEGIN
        SELECT CAST(0 AS BIGINT) AS [ConcessionId];
        RETURN;
    END

    INSERT INTO [fee].[FeeConcessions] ([DemandId], [StudentId], [ConcessionType], [AmountInr], [Reason], [Status])
    VALUES (@DemandId, @StudentId, @ConcessionType, @AmountInr, @Reason, N'Pending');

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [ConcessionId];
END;
GO
