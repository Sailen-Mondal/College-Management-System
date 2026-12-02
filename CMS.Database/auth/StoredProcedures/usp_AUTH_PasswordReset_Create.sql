-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Creates a single-use hashed password reset token while invalidating prior unused reset tokens for the user (FR-AUTH-04).

CREATE PROCEDURE [auth].[usp_AUTH_PasswordReset_Create]
    @UserId       BIGINT,
    @OtpHash      NVARCHAR(256),
    @ExpiresAtUtc DATETIME2(3)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @TokenId BIGINT = 0;

    BEGIN TRAN;

    UPDATE [auth].[PasswordResetTokens]
    SET [ConsumedAtUtc] = @NowUtc
    WHERE [UserId] = @UserId
      AND [ConsumedAtUtc] IS NULL;

    INSERT INTO [auth].[PasswordResetTokens]
    (
        [UserId],
        [OtpHash],
        [ExpiresAtUtc],
        [ConsumedAtUtc],
        [CreatedAtUtc]
    )
    VALUES
    (
        @UserId,
        @OtpHash,
        @ExpiresAtUtc,
        NULL,
        @NowUtc
    );

    SET @TokenId = CAST(SCOPE_IDENTITY() AS BIGINT);

    COMMIT TRAN;

    SELECT
        @TokenId      AS [TokenId],
        @ExpiresAtUtc AS [ExpiresAtUtc],
        @NowUtc       AS [CreatedAtUtc];
END;
GO
