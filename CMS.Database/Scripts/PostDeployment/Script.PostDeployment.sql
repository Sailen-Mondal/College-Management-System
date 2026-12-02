-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Master post-deployment script configuring least-privilege role permissions and invoking all 14 module seed scripts.

-- Grant EXECUTE-only access on module and shared schemas to least-privilege application role.
GRANT EXECUTE ON SCHEMA::[auth] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[mst] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[adm] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[sis] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[fac] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[tt] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[att] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[exam] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[fee] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[lib] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[ht] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[comm] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[audit] TO [cms_app];
GRANT EXECUTE ON SCHEMA::[logging] TO [cms_app];

-- Isolate structured log writes to cms_log_writer (CR #3: Serilog sink or TVP SP only).
GRANT SELECT, INSERT ON OBJECT::[logging].[AppLogs] TO [cms_log_writer];
GRANT EXECUTE ON OBJECT::[logging].[usp_LOG_AppLogs_BulkInsert] TO [cms_log_writer];
GRANT EXECUTE ON TYPE::[logging].[AppLogTableType] TO [cms_log_writer];
GO

-- Execute idempotent module seeds in deterministic dependency order.
:r .\Seeds\01_Auth_Seed.sql
:r .\Seeds\02_MasterData_Seed.sql
:r .\Seeds\03_Admissions_Seed.sql
:r .\Seeds\04_SIS_Seed.sql
:r .\Seeds\05_Faculty_Seed.sql
:r .\Seeds\06_Timetable_Seed.sql
:r .\Seeds\07_Attendance_Seed.sql
:r .\Seeds\08_Exams_Seed.sql
:r .\Seeds\09_Fees_Seed.sql
:r .\Seeds\10_Library_Seed.sql
:r .\Seeds\11_HostelTransport_Seed.sql
:r .\Seeds\12_Communication_Seed.sql
:r .\Seeds\13_Portal_Menu_Seed.sql
:r .\Seeds\14_ReportsAudit_Menu_Seed.sql
GO
