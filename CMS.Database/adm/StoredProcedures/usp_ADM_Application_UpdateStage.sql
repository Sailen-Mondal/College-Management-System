-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Transitions application scrutiny stage and stores enrolled SIS ID/EnrolmentNo on admission (FR-ADM-04, FR-ADM-06).

CREATE PROCEDURE [adm].[usp_ADM_Application_UpdateStage]
    @ApplicationId     BIGINT,
    @ToStatus          NVARCHAR(24),
    @Remarks           NVARCHAR(300) = NULL,
    @ActorUserId       BIGINT        = NULL,
    @EnrolledStudentId BIGINT        = NULL,
    @EnrolmentNo       NVARCHAR(32)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @FromStatus NVARCHAR(24);

    BEGIN TRAN;

    SELECT TOP (1) @FromStatus = [ScrutinyStatus]
    FROM [adm].[Applications] WITH (UPDLOCK, HOLDLOCK)
    WHERE [ApplicationId] = @ApplicationId;

    IF @FromStatus IS NULL
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    UPDATE [adm].[Applications]
    SET
        [ScrutinyStatus]    = @ToStatus,
        [EnrolledStudentId] = ISNULL(@EnrolledStudentId, [EnrolledStudentId]),
        [EnrolmentNo]       = ISNULL(@EnrolmentNo, [EnrolmentNo]),
        [RejectionReason]   = CASE WHEN @ToStatus = N'Rejected' THEN @Remarks ELSE [RejectionReason] END,
        [UpdatedAtUtc]      = SYSUTCDATETIME()
    WHERE [ApplicationId] = @ApplicationId;

    INSERT INTO [adm].[ApplicationStageLogs] ([ApplicationId], [FromStatus], [ToStatus], [Remarks], [ActorUserId])
    VALUES (@ApplicationId, @FromStatus, @ToStatus, @Remarks, @ActorUserId);

    COMMIT TRAN;

    SELECT 1 AS [RowsAffected];
END;
GO
