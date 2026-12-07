# CMS.Database/fee/Tables

## Overview
Defines the relational tables for the fees and finance (`fee`) schema, covering fee structures, student fee demands, payment receipts and cheque clearance state, concessions, refunds, and idempotent payment gateway webhook logs.

## Interface
- `[FeeStructures.sql:fee.FeeStructures]`: Program/semester fee schedules (`StructureId` PK, `AcademicYearId`, `ProgramId`, `SemesterNumber`, `FeeCategory`, `FeeHeadCode`, `FeeHeadName`, `AmountInr`, `InstallmentsAllowed`, `DueDate`, `LateFinePerDayInr`, `IsActive`, `UpdatedAtUtc`).
- `[StudentFeeDemands.sql:fee.StudentFeeDemands]`: Student payable fee ledger (`DemandId` PK, `DemandNo` UQ, `AcademicYearId`, `SemesterNumber`, `StudentId`, `FeeCategory`, `FeeHeadCode`, `SourceModule`, `SourceRecordId`, `AmountInr`, `ConcessionAmountInr`, `PaidAmountInr`, `DueDate`, `DemandStatus`; index `IX_fee_Demands_Student_Status`).
- `[FeePayments.sql:fee.FeePayments]`: Payment receipts and instrument clearance tracking (`PaymentId` PK, `ReceiptNo` UQ, `DemandId`, `StudentId`, `AmountInr`, `PaymentMode`, `GatewayOrderId`, `GatewayPaymentId`, `InstrumentNo`, `BankName`, `ClearanceStatus`, `BouncePenaltyInr`, `PaidAtUtc`; index `IX_fee_Payments_Student_Clearance`).
- `[FeeConcessions.sql:fee.FeeConcessions]`: Scholarship and fee waiver requests (`ConcessionId` PK, `DemandId`, `StudentId`, `ConcessionType`, `AmountInr`, `Reason`, `Status`, `ReviewedByUserId`, `ReviewedAtUtc`).
- `[FeeRefunds.sql:fee.FeeRefunds]`: Payment refund requests and review state (`RefundId` PK, `PaymentId`, `StudentId`, `AmountInr`, `Reason`, `Status`, `ReviewedByUserId`, `ReviewedAtUtc`).
- `[ProcessedWebhooks.sql:fee.ProcessedWebhooks]`: Idempotency store for gateway webhooks (`WebhookEventId` PK, `GatewayName`, `PaymentId`, `PayloadHashHex`, `ProcessedAtUtc`).

## Invariants
- `fee.FeeStructures` enforces UQ `(AcademicYearId, ProgramId, SemesterNumber, FeeHeadCode)`, FKs to `mst.AcademicYears` and `mst.Programs`, and `FeeCategory IN ('Tuition','Exam','Hostel','Transport','Library','Misc')`.
- `fee.StudentFeeDemands` enforces `UQ_fee_Demands_No`, FK to `sis.Students`, and `DemandStatus IN ('Pending','Partial','Paid','Waived','Cancelled')`.
- `fee.FeePayments` enforces `UQ_fee_Payments_ReceiptNo`, FK to `fee.StudentFeeDemands`, `PaymentMode IN ('Online','Cash','Cheque','DD')`, and `ClearanceStatus IN ('Cleared','PendingClearance','Bounced')`.
- `fee.FeeConcessions` enforces FK to `fee.StudentFeeDemands` and `Status IN ('Pending','Approved','Rejected')`.
- `fee.FeeRefunds` enforces FK to `fee.FeePayments` and `Status IN ('Pending','Approved','Processed','Rejected')`.
- `fee.ProcessedWebhooks` enforces clustered PK on `WebhookEventId` for single-execution gateway replay protection.

## Side Effects
- Static DDL definitions creating 6 `[fee]` schema tables, constraints, defaults, and indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
