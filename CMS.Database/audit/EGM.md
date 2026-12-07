# CMS.Database/audit

## Overview
Groups the database tables and stored procedures for the Audit, Regulatory MIS, and DPDP Act 2023 Compliance (`audit`) schema, including yearly partitioned entity audit trails, consent and erasure ledgers, and executive/NAAC reporting queries.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 8 stored procedures for immutable audit insertion/search, DPDP consent/erasure workflows, and executive KPI/NAAC profile queries.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 3 tables across 2 DDL files (`AuditLog` partitioned on `PS_AuditLog_Yearly`, `DpdpConsentRecords`, `DpdpErasureRequests`).
