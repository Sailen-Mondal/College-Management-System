-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates or updates an academic calendar event with date range validation (FR-COM-03).

CREATE PROCEDURE [comm].[usp_COM_AcademicEvent_Upsert]
    @AcademicEventId  BIGINT         = NULL,
    @AcademicYearId   BIGINT         = NULL,
    @DepartmentId     BIGINT         = NULL,
    @Title            NVARCHAR(200),
    @EventType        NVARCHAR(40),
    @Description      NVARCHAR(2000) = NULL,
    @Venue            NVARCHAR(150)  = NULL,
    @StartDateTimeUtc DATETIME2(3),
    @EndDateTimeUtc   DATETIME2(3),
    @IsAllDay         BIT            = 0,
    @AudienceRoleCode NVARCHAR(64)   = NULL,
    @Status           NVARCHAR(24)   = N'Scheduled',
    @ActorUserId      BIGINT         = NULL,
    @ActorName        NVARCHAR(150)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @EndDateTimeUtc < @StartDateTimeUtc
    BEGIN
        THROW 50034, N'Event EndDateTimeUtc cannot be earlier than StartDateTimeUtc.', 1;
    END;

    DECLARE @EffectiveRole NVARCHAR(64) = NULLIF(UPPER(LTRIM(RTRIM(@AudienceRoleCode))), N'');
    DECLARE @EffectiveStatus NVARCHAR(24) = COALESCE(NULLIF(LTRIM(RTRIM(@Status)), N''), N'Scheduled');
    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    IF @AcademicEventId IS NOT NULL AND @AcademicEventId > 0
    BEGIN
        UPDATE [comm].[AcademicEvents]
        SET
            [AcademicYearId]   = @AcademicYearId,
            [DepartmentId]     = @DepartmentId,
            [Title]            = @Title,
            [EventType]        = @EventType,
            [Description]      = @Description,
            [Venue]            = @Venue,
            [StartDateTimeUtc] = @StartDateTimeUtc,
            [EndDateTimeUtc]   = @EndDateTimeUtc,
            [IsAllDay]         = @IsAllDay,
            [AudienceRoleCode] = @EffectiveRole,
            [Status]           = @EffectiveStatus,
            [UpdatedAtUtc]     = @NowUtc
        WHERE [AcademicEventId] = @AcademicEventId;

        IF @@ROWCOUNT = 0
        BEGIN
            THROW 50035, N'Academic event was not found.', 1;
        END;

        SELECT @AcademicEventId AS [AcademicEventId];
        RETURN;
    END;

    INSERT INTO [comm].[AcademicEvents]
    (
        [AcademicYearId],
        [DepartmentId],
        [Title],
        [EventType],
        [Description],
        [Venue],
        [StartDateTimeUtc],
        [EndDateTimeUtc],
        [IsAllDay],
        [AudienceRoleCode],
        [Status],
        [CreatedByUserId],
        [CreatedByName],
        [CreatedAtUtc],
        [UpdatedAtUtc]
    )
    VALUES
    (
        @AcademicYearId,
        @DepartmentId,
        @Title,
        @EventType,
        @Description,
        @Venue,
        @StartDateTimeUtc,
        @EndDateTimeUtc,
        @IsAllDay,
        @EffectiveRole,
        @EffectiveStatus,
        @ActorUserId,
        @ActorName,
        @NowUtc,
        @NowUtc
    );

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [AcademicEventId];
END;
GO
