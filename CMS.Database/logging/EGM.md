# CMS.Database/logging

## Overview
Groups the database user-defined table type, table, and bulk-insert stored procedure for the isolated structured application logging (`logging`) schema (CR #3).

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - Defines `logging.usp_LOG_AppLogs_BulkInsert` for batched TVP log ingestion.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - Defines `logging.AppLogs` written by the isolated `cms_log_writer` role.
- `Types`: [./Types/EGM.md](./Types/EGM.md) - Defines `logging.AppLogTableType` TVP for batched structured log rows.
