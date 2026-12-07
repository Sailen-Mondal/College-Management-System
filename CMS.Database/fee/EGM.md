# CMS.Database/fee

## Overview
Groups the database sequences, tables, and stored procedures for the Fees and Finance (`fee`) schema, supporting fee structures, term and cross-module student demands, payment receipts, cheque clearance/bounces, concessions, refunds, and idempotent payment webhook processing.

## Subdirectories & Boundaries
- `Sequences`: [./Sequences/EGM.md](./Sequences/EGM.md) - Defines `fee.SeqReceiptNumber` monotonic sequence for payment receipt numbers.
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 15 stored procedures for fee structures, term/service demand generation, payment/cheque/webhook settlement, concessions, refunds, and dues eligibility.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 6 tables (`FeeStructures`, `StudentFeeDemands`, `FeePayments`, `FeeConcessions`, `FeeRefunds`, `ProcessedWebhooks`).
