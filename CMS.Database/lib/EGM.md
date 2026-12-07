# CMS.Database/lib

## Overview
Groups the database tables and stored procedures for the Library Management (`lib`) schema, covering bibliographic catalog entries, barcoded copies, library members, borrowing policies, atomic circulation loans, INR fines, and OPAC reservation holds.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 17 stored procedures for OPAC search, book/copy/member/policy management, atomic issue/renew/return with fine calculation and hold promotion, and reservation lifecycle.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 7 tables (`Books`, `BookCopies`, `LibraryMembers`, `BorrowingPolicies`, `BookLoans`, `LibraryFines`, `BookReservations`).
