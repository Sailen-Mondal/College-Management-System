-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Lists user accounts with optional search, role, active-state filters, and pagination (FR-AUTH-06).

CREATE PROCEDURE [auth].[usp_AUTH_User_List]
    @SearchTerm NVARCHAR(100) = NULL,
    @RoleCode   NVARCHAR(64)  = NULL,
    @IsActive   BIT           = NULL,
    @PageNumber INT           = 1,
    @PageSize   INT           = 25
AS
BEGIN
    SET NOCOUNT ON;

    IF @PageNumber IS NULL OR @PageNumber < 1 SET @PageNumber = 1;
    IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 25;
    IF @PageSize > 200 SET @PageSize = 200;

    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;

    SELECT
        u.[UserId],
        u.[Username],
        u.[Email],
        u.[FullName],
        u.[DepartmentId],
        u.[StudentId],
        u.[FacultyId],
        u.[IsActive],
        u.[MustChangePassword],
        u.[IsTwoFactorEnabled],
        u.[FailedLoginCount],
        u.[LockoutEndUtc],
        u.[LastLoginAtUtc],
        u.[PasswordUpdatedAtUtc],
        u.[CreatedAtUtc],
        u.[UpdatedAtUtc],
        rolesAgg.[RoleCodesCsv]
    FROM [auth].[Users] AS u
    OUTER APPLY
    (
        SELECT
            STRING_AGG(CAST(r.[RoleCode] AS NVARCHAR(MAX)), N',') WITHIN GROUP (ORDER BY r.[RoleCode] ASC) AS [RoleCodesCsv]
        FROM [auth].[UserRoles] AS ur
        INNER JOIN [auth].[Roles] AS r
            ON r.[RoleId] = ur.[RoleId]
           AND r.[IsActive] = 1
        WHERE ur.[UserId] = u.[UserId]
    ) AS rolesAgg
    WHERE (@IsActive IS NULL OR u.[IsActive] = @IsActive)
      AND (
            @SearchTerm IS NULL
            OR u.[Username] LIKE N'%' + @SearchTerm + N'%'
            OR u.[Email] LIKE N'%' + @SearchTerm + N'%'
            OR u.[FullName] LIKE N'%' + @SearchTerm + N'%'
          )
      AND (
            @RoleCode IS NULL
            OR EXISTS
            (
                SELECT 1
                FROM [auth].[UserRoles] AS urFilter
                INNER JOIN [auth].[Roles] AS rFilter
                    ON rFilter.[RoleId] = urFilter.[RoleId]
                WHERE urFilter.[UserId] = u.[UserId]
                  AND rFilter.[RoleCode] = @RoleCode
            )
          )
    ORDER BY u.[CreatedAtUtc] DESC, u.[UserId] DESC
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY
    OPTION (RECOMPILE);

    SELECT COUNT_BIG(1) AS [TotalCount]
    FROM [auth].[Users] AS u
    WHERE (@IsActive IS NULL OR u.[IsActive] = @IsActive)
      AND (
            @SearchTerm IS NULL
            OR u.[Username] LIKE N'%' + @SearchTerm + N'%'
            OR u.[Email] LIKE N'%' + @SearchTerm + N'%'
            OR u.[FullName] LIKE N'%' + @SearchTerm + N'%'
          )
      AND (
            @RoleCode IS NULL
            OR EXISTS
            (
                SELECT 1
                FROM [auth].[UserRoles] AS urFilter
                INNER JOIN [auth].[Roles] AS rFilter
                    ON rFilter.[RoleId] = urFilter.[RoleId]
                WHERE urFilter.[UserId] = u.[UserId]
                  AND rFilter.[RoleCode] = @RoleCode
            )
          )
    OPTION (RECOMPILE);
END;
GO
