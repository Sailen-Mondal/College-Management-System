-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Persists generated merit rank and quota-allocated category slot on an application (FR-ADM-05).

CREATE PROCEDURE [adm].[usp_ADM_MeritList_SaveSlot]
    @ApplicationId     BIGINT,
    @MeritRank         INT,
    @AllocatedCategory NVARCHAR(24),
    @Shortlist         BIT    = 1,
    @ActorUserId       BIGINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PrevStatus NVARCHAR(24);
    SELECT TOP (1) @PrevStatus = [ScrutinyStatus] FROM [adm].[Applications] WHERE [ApplicationId] = @ApplicationId;

    IF @PrevStatus IS NULL
    BEGIN
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    DECLARE @NewStatus NVARCHAR(24) = CASE WHEN @Shortlist = 1 AND @PrevStatus IN (N'Submitted', N'Verified') THEN N'Shortlisted' ELSE @PrevStatus END;

    UPDATE [adm].[Applications]
    SET
        [MeritRank]         = @MeritRank,
        [AllocatedCategory] = @AllocatedCategory,
        [ScrutinyStatus]    = @NewStatus,
        [UpdatedAtUtc]      = SYSUTCDATETIME()
    WHERE [ApplicationId] = @ApplicationId;

    IF @NewStatus <> @PrevStatus
    BEGIN
        INSERT INTO [adm].[ApplicationStageLogs] ([ApplicationId], [FromStatus], [ToStatus], [Remarks], [ActorUserId])
        VALUES (@ApplicationId, @PrevStatus, @NewStatus, N'Shortlisted via merit quota allocation.', @ActorUserId);
    END

    SELECT 1 AS [RowsAffected];
END;
GO
