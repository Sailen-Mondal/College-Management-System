-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Enforces 168-hour cooldown hysteresis per student per subject before recording a low-attendance alert (FR-ATT-04).

CREATE PROCEDURE [att].[usp_ATT_Alert_TryRecordCooldown]
    @AcademicYearId   BIGINT,
    @StudentId        BIGINT,
    @CourseId         BIGINT,
    @CurrentPercent   DECIMAL(5, 2),
    @ThresholdPercent DECIMAL(5, 2) = 75.00,
    @Channel          NVARCHAR(16)  = N'SMS',
    @Recipient        NVARCHAR(256),
    @CooldownHours    INT           = 168,
    @OutboxJobId      BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @CooldownHours IS NULL OR @CooldownHours < 1 SET @CooldownHours = 168;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @Allowed BIT = 0;

    BEGIN TRAN;

    IF NOT EXISTS
    (
        SELECT 1
        FROM [att].[AttendanceThresholdAlerts] WITH (UPDLOCK, HOLDLOCK)
        WHERE [AcademicYearId] = @AcademicYearId
          AND [StudentId] = @StudentId
          AND [CourseId] = @CourseId
          AND [CooldownUntilUtc] > @NowUtc
    )
    BEGIN
        INSERT INTO [att].[AttendanceThresholdAlerts]
        (
            [AcademicYearId],
            [StudentId],
            [CourseId],
            [CurrentPercent],
            [ThresholdPercent],
            [Channel],
            [Recipient],
            [OutboxJobId],
            [AlertSentAtUtc],
            [CooldownUntilUtc]
        )
        VALUES
        (
            @AcademicYearId,
            @StudentId,
            @CourseId,
            @CurrentPercent,
            @ThresholdPercent,
            @Channel,
            @Recipient,
            @OutboxJobId,
            @NowUtc,
            DATEADD(HOUR, @CooldownHours, @NowUtc)
        );

        SET @Allowed = 1;
    END

    COMMIT TRAN;

    SELECT @Allowed AS [ShouldDispatch];
END;
GO
