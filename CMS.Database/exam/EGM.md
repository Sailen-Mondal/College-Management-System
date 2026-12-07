# CMS.Database/exam

## Overview
Groups the database tables and stored procedures for the Examination (`exam`) schema, managing assessment types, semester exam cycles, clash-free date sheets, 3-tier hall ticket eligibility, mark entry/locking/moderation, and CBCS course and semester results.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 16 stored procedures for exam types, cycle creation/publication, clash-checked date sheets, hall ticket eligibility, mark locking/moderation, and CBCS result persistence.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 8 tables across 7 DDL files (`ExamTypes`, `ExamCycles`, `ExamDateSheets`, `HallTickets`, `ExamMarks`, `MarkModerations`, `StudentCourseResults`, `StudentSemesterResults`).
