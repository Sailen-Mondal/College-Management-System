-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Updates lifecycle status (Draft, Published, Archived) and pin flag of a notice (FR-COM-01).

CREATE PROCEDURE [comm].[usp_COM_Notice_UpdateStatus]
    @NoticeId    BIGINT,
    @NewStatus   NVARCHAR(24),
    @IsPinned    BIT    = NULL,
    @ActorUserId BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @NewStatus NOT IN (N'Draft', N'Published', N'Archived')
    BEGIN
        THROW 50032, N'Unsupported notice status.', 1;
    END;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    UPDATE [comm].[Notices]
    SET
        [Status]            = @NewStatus,
        [IsPinned]          = COALESCE(@IsPinned, [IsPinned]),
        [PublishedAtUtc]    = CASE
                                  WHEN @NewStatus = N'Published' AND [PublishedAtUtc] IS NULL THEN @NowUtc
                                  ELSE [PublishedAtUtc]
                              END,
        [PublishedByUserId] = CASE
                                  WHEN @NewStatus = N'Published' AND [PublishedByUserId] IS NULL THEN @ActorUserId
                                  ELSE [PublishedByUserId]
                              END,
        [UpdatedAtUtc]      = @NowUtc
    WHERE [NoticeId] = @NoticeId;

    SELECT @@ROWCOUNT AS [UpdatedCount];
END;
GO
