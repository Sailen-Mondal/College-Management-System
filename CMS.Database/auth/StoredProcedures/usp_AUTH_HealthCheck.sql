-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Lightweight readiness health-check procedure verifying SQL connectivity and cms_app EXECUTE permissions.

CREATE PROCEDURE [auth].[usp_AUTH_HealthCheck]
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        CAST(1 AS BIT) AS [IsHealthy],
        DB_NAME() AS [DatabaseName],
        SYSUTCDATETIME() AS [ServerTimeUtc],
        CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(128)) AS [SqlProductVersion];
END;
GO
