-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Resolves active user recipients matching a notice's targeting rules for Email/In-App dispatch (FR-COM-01, FR-COM-02).

CREATE PROCEDURE [comm].[usp_COM_Notice_GetTargetRecipients]
    @NoticeId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM [comm].[Notices] WHERE [NoticeId] = @NoticeId)
    BEGIN
        RETURN;
    END;

    IF NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] WHERE [NoticeId] = @NoticeId)
    BEGIN
        SELECT DISTINCT
            u.[UserId],
            u.[Username],
            u.[Email],
            u.[FullName]
        FROM [auth].[Users] AS u
        WHERE u.[IsActive] = 1
        ORDER BY u.[UserId] ASC;
        RETURN;
    END;

    SELECT DISTINCT
        u.[UserId],
        u.[Username],
        u.[Email],
        u.[FullName]
    FROM [auth].[Users] AS u
    WHERE u.[IsActive] = 1
      AND EXISTS (
          SELECT 1
          FROM [comm].[NoticeTargets] AS nt
          WHERE nt.[NoticeId] = @NoticeId
            AND (nt.[DepartmentId] IS NULL OR u.[DepartmentId] IS NULL OR u.[DepartmentId] = nt.[DepartmentId])
            AND (
                nt.[TargetRoleCode] IS NULL
                OR UPPER(nt.[TargetRoleCode]) = N'ALL'
                OR EXISTS (
                    SELECT 1
                    FROM [auth].[UserRoles] AS ur
                    INNER JOIN [auth].[Roles] AS r ON r.[RoleId] = ur.[RoleId]
                    WHERE ur.[UserId] = u.[UserId]
                      AND r.[IsActive] = 1
                      AND UPPER(r.[RoleCode]) = UPPER(nt.[TargetRoleCode])
                )
            )
      )
    ORDER BY u.[UserId] ASC;
END;
GO
