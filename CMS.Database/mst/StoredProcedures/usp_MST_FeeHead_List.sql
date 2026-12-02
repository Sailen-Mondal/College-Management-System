-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists fee heads optionally filtered by category and active status (FR-MST-04).

CREATE PROCEDURE [mst].[usp_MST_FeeHead_List]
    @Category   NVARCHAR(32) = NULL,
    @ActiveOnly BIT          = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [FeeHeadId],
        [FeeHeadCode],
        [FeeHeadName],
        [Category],
        [IsRefundable],
        [IsActive]
    FROM [mst].[FeeHeads]
    WHERE (@Category IS NULL OR [Category] = @Category)
      AND (@ActiveOnly IS NULL OR [IsActive] = @ActiveOnly)
    ORDER BY [Category] ASC, [FeeHeadName] ASC;
END;
GO
