-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Retrieves a single academic calendar event by ID (FR-COM-03).

CREATE PROCEDURE [comm].[usp_COM_AcademicEvent_GetById]
    @AcademicEventId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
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
    WHERE e.[AcademicEventId] = @AcademicEventId;
END;
GO
