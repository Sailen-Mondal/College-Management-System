-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Activates or deactivates a faculty subject allocation record (FR-FAC-02).

CREATE PROCEDURE [fac].[usp_FAC_SubjectAllocation_Deactivate]
    @SubjectAllocationId BIGINT,
    @IsActive            BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE [fac].[SubjectAllocations]
    SET
        [IsActive]     = @IsActive,
        [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [SubjectAllocationId] = @SubjectAllocationId;

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
