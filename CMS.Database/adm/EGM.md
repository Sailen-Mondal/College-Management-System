# CMS.Database/adm

## Overview
Groups the database tables and stored procedures for the Admissions (`adm`) schema, managing admission cycles, category seat matrices, online applications, document verification metadata, payment tracking, merit allocation, and scrutiny stage audit trails.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 10 stored procedures for cycle management, application submission, document attachment, payment recording, merit listing, stage transitions, and analytics.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 4 tables (`AdmissionCycles`, `ApplicationDocuments`, `Applications`, `ApplicationStageLogs`) enforcing reservation quotas and application lifecycle constraints.
