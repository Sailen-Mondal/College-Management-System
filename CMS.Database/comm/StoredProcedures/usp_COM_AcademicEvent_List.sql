-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists academic calendar events with year, department, type, date window, and audience filtering (FR-COM-03).

CREATE PROCEDURE [comm].[usp_COM_AcademicEvent_List]
    @AcademicYearId   BIGINT        = NULL,
    @DepartmentId     BIGINT        = NULL,
    @EventType        NVARCHAR(40)  = NULL,
    @Status           NVARCHAR(24)  = NULL,
    @FromUtc          DATETIME2(3)  = NULL,
    @ToUtc            DATETIME2(3)  = NULL,
    @RoleCodesCsv     NVARCHAR(500) = NULL,
    @MatchAudience    BIT           = 0,
    @IncludeCancelled BIT           = 0,
    @MaxRows          INT           = 150
AS
BEGIN
    SET NOCOUNT ON;

    IF @MaxRows IS NULL OR @MaxRows < 1 SET @MaxRows = 150;
    IF @MaxRows > 500 SET @MaxRows = 500;

    DECLARE @TrimmedRoles NVARCHAR(500) = NULLIF(LTRIM(RTRIM(@RoleCodesCsv)), N'');

    SELECT TOP (@MaxRows)
        e.[AcademicEventId],
        e.[AcademicYearId],
        ay.[YearCode] AS [AcademicYearCode],
        e.[DepartmentId],
        d.[DepartmentCode],
        d.[DepartmentName],
        e.[Title],
        e.[EventType],
        e.[Description],
        e.[Venue],
        e.[StartDateTimeUtc],
        e.[EndDateTimeUtc],
        e.[IsAllDay],
        e.[AudienceRoleCode],
        e.[Status],
        e.[CreatedByUserId],
        e.[CreatedByName],
        e.[CreatedAtUtc],
        e.[UpdatedAtUtc]
    FROM [comm].[AcademicEvents] AS e
    LEFT JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = e.[AcademicYearId]
    LEFT JOIN [mst].[Departments] AS d ON d.[DepartmentId] = e.[DepartmentId]
    WHERE (@AcademicYearId IS NULL OR e.[AcademicYearId] = @AcademicYearId)
      AND (@EventType IS NULL OR e.[EventType] = @EventType)
      AND (@Status IS NULL OR e.[Status] = @Status)
      AND (@IncludeCancelled = 1 OR e.[Status] <> N'Cancelled')
      AND (@FromUtc IS NULL OR e.[EndDateTimeUtc] >= @FromUtc)
      AND (@ToUtc IS NULL OR e.[StartDateTimeUtc] <= @ToUtc)
      AND (
          (@MatchAudience = 1 AND (@DepartmentId IS NULL OR e.[DepartmentId] IS NULL OR e.[DepartmentId] = @DepartmentId))
          OR (@MatchAudience = 0 AND (@DepartmentId IS NULL OR e.[DepartmentId] = @DepartmentId))
      )
      AND (
          @MatchAudience = 0
          OR @TrimmedRoles = N'*'
          OR e.[AudienceRoleCode] IS NULL
          OR UPPER(e.[AudienceRoleCode]) = N'ALL'
          OR (
              @TrimmedRoles IS NOT NULL
              AND EXISTS (
                  SELECT 1
                  FROM STRING_SPLIT(@TrimmedRoles, N',') AS r
                  WHERE UPPER(LTRIM(RTRIM(r.[value]))) = UPPER(e.[AudienceRoleCode])
              )
          )
      )
    ORDER BY e.[StartDateTimeUtc] ASC, e.[AcademicEventId] ASC;
END;
GO
