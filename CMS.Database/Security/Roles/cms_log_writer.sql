-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Isolated logging database role permitted to write structured logs into [logging].[AppLogs].

CREATE ROLE [cms_log_writer]
    AUTHORIZATION [dbo];
GO
