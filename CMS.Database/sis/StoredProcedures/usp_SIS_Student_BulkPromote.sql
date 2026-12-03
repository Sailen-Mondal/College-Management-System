-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Bulk promotes, detains, or graduates eligible students across semesters and records audit history (FR-STU-03, FR-STU-04).

CREATE PROCEDURE [sis].[usp_SIS_Student_BulkPromote]
    @AcademicYearId   BIGINT,
    @ProgramId        BIGINT,
    @FromSemester     INT,
    @ToSemester       INT,
    @Decision         NVARCHAR(24),
    @SectionId        BIGINT        = NULL,
    @Remarks          NVARCHAR(250) = NULL,
    @PromotedByUserId BIGINT        = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NewStatus NVARCHAR(24) = CASE
        WHEN @Decision = N'Detained' THEN N'Detained'
        WHEN @Decision = N'PassedOut' THEN N'PassedOut'
        ELSE N'Active'
    END;

    DECLARE @Targets TABLE
    (
        [StudentId] BIGINT NOT NULL
    );

    BEGIN TRAN;

    INSERT INTO @Targets ([StudentId])
    SELECT [StudentId]
    FROM [sis].[Students] WITH (UPDLOCK, HOLDLOCK)
    WHERE [AcademicYearId] = @AcademicYearId
      AND [ProgramId] = @ProgramId
      AND [CurrentSemester] = @FromSemester
      AND (@SectionId IS NULL OR [SectionId] = @SectionId)
      AND [Status] = N'Active';

    UPDATE s
    SET
        [CurrentSemester] = CASE WHEN @Decision = N'Promoted' THEN @ToSemester ELSE s.[CurrentSemester] END,
        [Status]          = @NewStatus,
        [UpdatedAtUtc]    = SYSUTCDATETIME()
    FROM [sis].[Students] AS s
    INNER JOIN @Targets AS t ON t.[StudentId] = s.[StudentId];

    DECLARE @Affected INT = @@ROWCOUNT;

    INSERT INTO [sis].[StudentPromotions]
    ([AcademicYearId], [StudentId], [FromSemester], [ToSemester], [Decision], [Remarks], [PromotedByUserId])
    SELECT
        @AcademicYearId, t.[StudentId], @FromSemester, @ToSemester, @Decision, @Remarks, @PromotedByUserId
    FROM @Targets AS t;

    COMMIT TRAN;

    SELECT @Affected AS [AffectedCount];
END;
GO
