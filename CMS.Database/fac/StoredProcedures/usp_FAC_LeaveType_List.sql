-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists configured faculty leave types and annual quota defaults (FR-FAC-03).

CREATE PROCEDURE [fac].[usp_FAC_LeaveType_List]
    @ActiveOnly BIT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [LeaveTypeId],
        [LeaveCode],
        [LeaveName],
        [DefaultAnnualQuota],
        [IsPaid],
        [AllowCarryForward],
        [MaxConsecutiveDays],
        [RequiresDocument],
        [IsActive],
        [CreatedAtUtc]
    FROM [fac].[LeaveTypes]
    WHERE (@ActiveOnly IS NULL OR [IsActive] = @ActiveOnly)
    ORDER BY [LeaveCode] ASC;
END;
GO
