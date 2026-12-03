-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Lists classrooms, laboratories, and seminar halls with department, type, and search filters (FR-TT-01).

CREATE PROCEDURE [tt].[usp_TT_Room_List]
    @DepartmentId BIGINT        = NULL,
    @RoomType     NVARCHAR(24)  = NULL,
    @ActiveOnly   BIT           = NULL,
    @SearchTerm   NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        r.[RoomId],
        r.[DepartmentId],
        d.[DepartmentCode],
        d.[DepartmentName],
        r.[RoomCode],
        r.[RoomName],
        r.[BuildingName],
        r.[FloorLabel],
        r.[RoomType],
        r.[Capacity],
        r.[HasProjector],
        r.[HasComputers],
        r.[IsActive],
        r.[CreatedAtUtc],
        r.[UpdatedAtUtc]
    FROM [tt].[Rooms] AS r
    LEFT JOIN [mst].[Departments] AS d ON d.[DepartmentId] = r.[DepartmentId]
    WHERE (@DepartmentId IS NULL OR r.[DepartmentId] = @DepartmentId)
      AND (@RoomType IS NULL OR r.[RoomType] = @RoomType)
      AND (@ActiveOnly IS NULL OR r.[IsActive] = @ActiveOnly)
      AND (
          @SearchTerm IS NULL
          OR r.[RoomCode] LIKE N'%' + @SearchTerm + N'%'
          OR r.[RoomName] LIKE N'%' + @SearchTerm + N'%'
          OR r.[BuildingName] LIKE N'%' + @SearchTerm + N'%'
      )
    ORDER BY r.[BuildingName] ASC, r.[RoomCode] ASC;
END;
GO
