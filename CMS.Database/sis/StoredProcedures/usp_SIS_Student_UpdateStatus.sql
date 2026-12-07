-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Updates a student status lifecycle state (Active, Detained, Transferred, Dropped, PassedOut) (FR-STU-04).

CREATE PROCEDURE [sis].[usp_SIS_Student_UpdateStatus]
    @StudentId BIGINT,
    @Status    NVARCHAR(24)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE [sis].[Students]
    SET [Status] = @Status, [UpdatedAtUtc] = SYSUTCDATETIME()
    WHERE [StudentId] = @StudentId;

    SELECT @@ROWCOUNT AS [RowsAffected];
END;
GO
