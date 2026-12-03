-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates or updates a notice/circular and atomically replaces its audience targeting rules (FR-COM-01).

CREATE PROCEDURE [comm].[usp_COM_Notice_Upsert]
    @NoticeId        BIGINT         = NULL,
    @NoticeNumber    NVARCHAR(40)   = NULL,
    @Title           NVARCHAR(200),
    @Category        NVARCHAR(40),
    @Priority        NVARCHAR(20)   = N'Normal',
    @Summary         NVARCHAR(400)  = NULL,
    @Body            NVARCHAR(MAX),
    @IsPinned        BIT            = 0,
    @Status          NVARCHAR(24)   = N'Draft',
    @AcademicYearId  BIGINT         = NULL,
    @ExpiresAtUtc    DATETIME2(3)   = NULL,
    @ActorUserId     BIGINT         = NULL,
    @ActorName       NVARCHAR(150)  = NULL,
    @TargetsJson     NVARCHAR(MAX)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveNoticeId BIGINT = @NoticeId;
    DECLARE @TrimmedNumber NVARCHAR(40) = NULLIF(LTRIM(RTRIM(@NoticeNumber)), N'');
    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @EffectiveStatus NVARCHAR(24) = COALESCE(NULLIF(LTRIM(RTRIM(@Status)), N''), N'Draft');
    DECLARE @EffectivePriority NVARCHAR(20) = COALESCE(NULLIF(LTRIM(RTRIM(@Priority)), N''), N'Normal');

    BEGIN TRAN;

    IF @EffectiveNoticeId IS NOT NULL AND @EffectiveNoticeId > 0
    BEGIN
        UPDATE [comm].[Notices]
        SET
            [NoticeNumber]      = COALESCE(@TrimmedNumber, [NoticeNumber]),
            [Title]             = @Title,
            [Category]          = @Category,
            [Priority]          = @EffectivePriority,
            [Summary]           = @Summary,
            [Body]              = @Body,
            [IsPinned]          = @IsPinned,
            [Status]            = @EffectiveStatus,
            [AcademicYearId]    = @AcademicYearId,
            [ExpiresAtUtc]      = @ExpiresAtUtc,
            [PublishedAtUtc]    = CASE
                                      WHEN @EffectiveStatus = N'Published' AND [PublishedAtUtc] IS NULL THEN @NowUtc
                                      ELSE [PublishedAtUtc]
                                  END,
            [PublishedByUserId] = CASE
                                      WHEN @EffectiveStatus = N'Published' AND [PublishedByUserId] IS NULL THEN @ActorUserId
                                      ELSE [PublishedByUserId]
                                  END,
            [UpdatedAtUtc]      = @NowUtc
        WHERE [NoticeId] = @EffectiveNoticeId;

        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK TRAN;
            THROW 50031, N'Notice was not found.', 1;
        END;
    END
    ELSE
    BEGIN
        DECLARE @TempNumber NVARCHAR(40) = COALESCE(@TrimmedNumber, CONCAT(N'TMP-', CONVERT(NVARCHAR(32), REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N''))));

        INSERT INTO [comm].[Notices]
        (
            [NoticeNumber],
            [Title],
            [Category],
            [Priority],
            [Summary],
            [Body],
            [IsPinned],
            [Status],
            [AcademicYearId],
            [PublishedAtUtc],
            [ExpiresAtUtc],
            [CreatedByUserId],
            [CreatedByName],
            [PublishedByUserId],
            [CreatedAtUtc],
            [UpdatedAtUtc]
        )
        VALUES
        (
            @TempNumber,
            @Title,
            @Category,
            @EffectivePriority,
            @Summary,
            @Body,
            @IsPinned,
            @EffectiveStatus,
            @AcademicYearId,
            CASE WHEN @EffectiveStatus = N'Published' THEN @NowUtc ELSE NULL END,
            @ExpiresAtUtc,
            @ActorUserId,
            @ActorName,
            CASE WHEN @EffectiveStatus = N'Published' THEN @ActorUserId ELSE NULL END,
            @NowUtc,
            @NowUtc
        );

        SET @EffectiveNoticeId = CAST(SCOPE_IDENTITY() AS BIGINT);

        IF @TrimmedNumber IS NULL
        BEGIN
            UPDATE [comm].[Notices]
            SET [NoticeNumber] = CONCAT(N'CIR-', YEAR(@NowUtc), N'-', RIGHT(CONCAT(N'000000', CAST(@EffectiveNoticeId AS NVARCHAR(12))), 6))
            WHERE [NoticeId] = @EffectiveNoticeId;
        END;
    END;

    DELETE FROM [comm].[NoticeTargets]
    WHERE [NoticeId] = @EffectiveNoticeId;

    IF @TargetsJson IS NOT NULL AND LTRIM(RTRIM(@TargetsJson)) <> N'' AND ISJSON(@TargetsJson) = 1
    BEGIN
        INSERT INTO [comm].[NoticeTargets]
        (
            [NoticeId],
            [TargetRoleCode],
            [DepartmentId],
            [ProgramId],
            [BatchLabel],
            [CreatedAtUtc]
        )
        SELECT
            @EffectiveNoticeId,
            NULLIF(UPPER(LTRIM(RTRIM(j.[TargetRoleCode]))), N''),
            j.[DepartmentId],
            j.[ProgramId],
            NULLIF(LTRIM(RTRIM(j.[BatchLabel])), N''),
            @NowUtc
        FROM OPENJSON(@TargetsJson)
        WITH
        (
            [TargetRoleCode] NVARCHAR(64) N'$.targetRoleCode',
            [DepartmentId]   BIGINT       N'$.departmentId',
            [ProgramId]      BIGINT       N'$.programId',
            [BatchLabel]     NVARCHAR(64) N'$.batchLabel'
        ) AS j;
    END;

    COMMIT TRAN;

    SELECT @EffectiveNoticeId AS [NoticeId];
END;
GO
