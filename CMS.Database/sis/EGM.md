# CMS.Database/sis

## Overview
Groups the database tables and stored procedures for the Student Information System and Self-Service Portal (`sis`) schema, managing master student records, admission-to-student conversion, bulk promotions, certificates, parent-ward mappings, and portal profile update requests.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 13 stored procedures for student CRUD, admission conversion, bulk promotion, certificates, parent-ward linking, and portal profile update workflows.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 5 tables (`Students`, `StudentPromotions`, `CertificateRequests`, `ParentStudentMap`, `ProfileUpdateRequests`).
