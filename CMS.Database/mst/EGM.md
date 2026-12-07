# CMS.Database/mst

## Overview
Groups the database tables and stored procedures for the Master Data and Configuration (`mst`) schema, managing institution profile, concurrent academic years, semesters, holidays, departments, programs, regulations, CBCS grading schemes, courses, sections, and fee heads.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 23 stored procedures providing List/Get and idempotent Upsert/UpdateState operations across all 11 master-data tables.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 11 tables (`InstitutionProfile`, `AcademicYears`, `Semesters`, `Holidays`, `Departments`, `Programs`, `Regulations`, `GradingSchemeEntries`, `Courses`, `Sections`, `FeeHeads`).
