-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Atomically creates/updates an attendance session and merges student markings via TVP (FR-ATT-01, FR-ATT-02).

CREATE PROCEDURE [att].[usp_ATT_Session_SaveMarkings]
    @TimetableEntryId        BIGINT,
    @AttendanceDate          DATE,
    @EditWindowExpiresAtUtc  DATETIME2(3),
    @ActorUserId             BIGINT        = NULL,
    @IsOverride              BIT           = 0,
    @OverrideReason          NVARCHAR(300) = NULL,
    @Records                 [att].[AttendanceRecordTableType] READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @AcademicYearId BIGINT;
    DECLARE @SemesterNumber INT;
    DECLARE @SectionId      BIGINT;
    DECLARE @CourseId       BIGINT;
    DECLARE @FacultyId      BIGINT;
    DECLARE @PeriodSlotId   BIGINT;

    SELECT
        @AcademicYearId = [AcademicYearId],
        @SemesterNumber = [SemesterNumber],
        @SectionId      = [SectionId],
        @CourseId       = [CourseId],
        @FacultyId      = [FacultyId],
        @PeriodSlotId   = [PeriodSlotId]
    FROM [tt].[TimetableEntries]
    WHERE [TimetableEntryId] = @TimetableEntryId
      AND [IsActive] = 1;

    IF @AcademicYearId IS NULL
    BEGIN
        THROW 50001, N'Active timetable entry was not found.', 1;
    END

    BEGIN TRAN;

    DECLARE @SessionId BIGINT;
    SELECT @SessionId = [SessionId]
    FROM [att].[AttendanceSessions] WITH (UPDLOCK, HOLDLOCK)
    WHERE [TimetableEntryId] = @TimetableEntryId
      AND [AttendanceDate] = @AttendanceDate;

    IF @SessionId IS NULL
    BEGIN
        INSERT INTO [att].[AttendanceSessions]
        (
            [TimetableEntryId],
            [AcademicYearId],
            [SemesterNumber],
            [SectionId],
            [CourseId],
            [FacultyId],
            [PeriodSlotId],
            [AttendanceDate],
            [EditWindowExpiresAtUtc],
            [IsLocked],
            [OverrideReason],
            [OverrideApprovedByUserId],
            [OverrideApprovedAtUtc],
            [CreatedByUserId],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @TimetableEntryId,
            @AcademicYearId,
            @SemesterNumber,
            @SectionId,
            @CourseId,
            @FacultyId,
            @PeriodSlotId,
            @AttendanceDate,
            @EditWindowExpiresAtUtc,
            0,
            CASE WHEN @IsOverride = 1 THEN @OverrideReason ELSE NULL END,
            CASE WHEN @IsOverride = 1 THEN @ActorUserId ELSE NULL END,
            CASE WHEN @IsOverride = 1 THEN SYSUTCDATETIME() ELSE NULL END,
            @ActorUserId,
            SYSUTCDATETIME(),
            SYSUTCDATETIME()
        );

        SET @SessionId = CAST(SCOPE_IDENTITY() AS BIGINT);
    END
    ELSE
    BEGIN
        UPDATE [att].[AttendanceSessions]
        SET
            [OverrideReason]           = CASE WHEN @IsOverride = 1 THEN @OverrideReason ELSE [OverrideReason] END,
            [OverrideApprovedByUserId] = CASE WHEN @IsOverride = 1 THEN @ActorUserId ELSE [OverrideApprovedByUserId] END,
            [OverrideApprovedAtUtc]    = CASE WHEN @IsOverride = 1 THEN SYSUTCDATETIME() ELSE [OverrideApprovedAtUtc] END,
            [UpdatedAtUtc]             = SYSUTCDATETIME()
        WHERE [SessionId] = @SessionId;
    END

    MERGE INTO [att].[AttendanceRecords] AS target
    USING @Records AS src
    ON target.[SessionId] = @SessionId AND target.[StudentId] = src.[StudentId]
    WHEN MATCHED THEN
        UPDATE SET
            target.[EnrolmentNo]  = src.[EnrolmentNo],
            target.[StudentName]  = src.[StudentName],
            target.[Status]       = src.[Status],
            target.[Remarks]      = src.[Remarks],
            target.[UpdatedAtUtc] = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN
        INSERT ([SessionId], [StudentId], [EnrolmentNo], [StudentName], [Status], [Remarks], [UpdatedAtUtc])
        VALUES (@SessionId, src.[StudentId], src.[EnrolmentNo], src.[StudentName], src.[Status], src.[Remarks], SYSUTCDATETIME());

    COMMIT TRAN;

    SELECT @SessionId AS [SessionId];
END;
GO
