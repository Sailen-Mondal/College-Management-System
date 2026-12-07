-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Approves or rejects a portal profile update request and updates SIS contact details on approval (FR-POR-04).

CREATE PROCEDURE [sis].[usp_POR_ProfileRequest_Review]
    @RequestId        BIGINT,
    @Status           NVARCHAR(24),
    @ReviewedByUserId BIGINT,
    @ReviewerRemarks  NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @StudentId BIGINT;
    DECLARE @Mob NVARCHAR(20);
    DECLARE @Email NVARCHAR(256);
    DECLARE @Addr NVARCHAR(250);
    DECLARE @Current NVARCHAR(24);

    BEGIN TRAN;

    SELECT TOP (1)
        @StudentId = [StudentId],
        @Mob       = [RequestedMobile],
        @Email     = [RequestedEmail],
        @Addr      = [RequestedAddress],
        @Current   = [Status]
    FROM [sis].[ProfileUpdateRequests] WITH (UPDLOCK, HOLDLOCK)
    WHERE [RequestId] = @RequestId;

    IF @StudentId IS NULL OR @Current <> N'Pending'
    BEGIN
        ROLLBACK TRAN;
        SELECT 0 AS [RowsAffected];
        RETURN;
    END

    UPDATE [sis].[ProfileUpdateRequests]
    SET
        [Status]           = @Status,
        [ReviewedByUserId] = @ReviewedByUserId,
        [ReviewerRemarks]  = @ReviewerRemarks,
        [ReviewedAtUtc]    = SYSUTCDATETIME()
    WHERE [RequestId] = @RequestId;

    IF @Status = N'Approved'
    BEGIN
        UPDATE [sis].[Students]
        SET
            [Mobile]       = ISNULL(NULLIF(LTRIM(RTRIM(@Mob)), N''), [Mobile]),
            [Email]        = ISNULL(NULLIF(LTRIM(RTRIM(@Email)), N''), [Email]),
            [AddressLine]  = ISNULL(NULLIF(LTRIM(RTRIM(@Addr)), N''), [AddressLine]),
            [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [StudentId] = @StudentId;
    END

    COMMIT TRAN;

    SELECT 1 AS [RowsAffected];
END;
GO
