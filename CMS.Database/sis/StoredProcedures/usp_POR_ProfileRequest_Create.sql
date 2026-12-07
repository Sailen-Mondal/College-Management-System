-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates a portal profile update request (FR-POR-04).

CREATE PROCEDURE [sis].[usp_POR_ProfileRequest_Create]
    @StudentId         BIGINT,
    @RequestedByUserId BIGINT,
    @RequestedMobile   NVARCHAR(20)  = NULL,
    @RequestedEmail    NVARCHAR(256) = NULL,
    @RequestedAddress  NVARCHAR(250) = NULL,
    @Reason            NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [sis].[ProfileUpdateRequests]
    ([StudentId], [RequestedByUserId], [RequestedMobile], [RequestedEmail], [RequestedAddress], [Reason], [Status])
    VALUES
    (@StudentId, @RequestedByUserId, @RequestedMobile, @RequestedEmail, @RequestedAddress, @Reason, N'Pending');

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [RequestId];
END;
GO
