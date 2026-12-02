-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Lists defined RBAC permissions optionally filtered by module code or active flag (FR-AUTH-03).

CREATE PROCEDURE [auth].[usp_AUTH_Permission_List]
    @ModuleCode NVARCHAR(32) = NULL,
    @ActiveOnly BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        [PermissionId],
        [PermissionCode],
        [ModuleCode],
        [Description],
        [IsActive]
    FROM [auth].[Permissions]
    WHERE (@ModuleCode IS NULL OR [ModuleCode] = @ModuleCode)
      AND (@ActiveOnly = 0 OR [IsActive] = 1)
    ORDER BY [ModuleCode] ASC, [PermissionCode] ASC;
END;
GO
