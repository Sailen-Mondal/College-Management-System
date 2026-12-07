# CMS.Database/fee/StoredProcedures

## Overview
Implements 15 stored procedures in the `fee` schema covering fee structure configuration, term and cross-module demand issuance, counter/online/cheque payment recording and webhook settlement, concessions, refunds, and student dues eligibility checks.

## Interface
- `[usp_FEE_Structure_List.sql:fee.usp_FEE_Structure_List]` and `[usp_FEE_Structure_Upsert.sql:fee.usp_FEE_Structure_Upsert]`: Lists active fee structures and MERGE-upserts by `(AcademicYearId, ProgramId, SemesterNumber, FeeHeadCode)`.
- `[usp_FEE_Demand_GenerateForTerm.sql:fee.usp_FEE_Demand_GenerateForTerm]`, `[usp_FEE_Demand_List.sql:fee.usp_FEE_Demand_List]`, and `[usp_FEE_StudentDemand_CreateFromService.sql:fee.usp_FEE_StudentDemand_CreateFromService]`: Batch-generates term demands for active students, lists demands with computed `BalanceInr`, and idempotently issues cross-module demands (`Hostel`, `Transport`, `Library`, `Misc`).
- `[usp_FEE_Payment_List.sql:fee.usp_FEE_Payment_List]`, `[usp_FEE_Payment_Record.sql:fee.usp_FEE_Payment_Record]`, `[usp_FEE_Payment_UpdateChequeStatus.sql:fee.usp_FEE_Payment_UpdateChequeStatus]`, and `[usp_FEE_Webhook_ProcessPayment.sql:fee.usp_FEE_Webhook_ProcessPayment]`: Lists payments, records payments using `fee.SeqReceiptNumber`, processes cheque clearance or bounce penalties (`CHQ-BOUNCE`), and idempotently handles gateway webhooks via `fee.ProcessedWebhooks`.
- `[usp_FEE_Concession_Create.sql:fee.usp_FEE_Concession_Create]`, `[usp_FEE_Concession_List.sql:fee.usp_FEE_Concession_List]`, and `[usp_FEE_Concession_Review.sql:fee.usp_FEE_Concession_Review]`: Creates, lists, and reviews fee concessions while updating demand balances when approved.
- `[usp_FEE_Refund_List.sql:fee.usp_FEE_Refund_List]` and `[usp_FEE_Refund_SaveOrReview.sql:fee.usp_FEE_Refund_SaveOrReview]`: Lists, creates, and reviews refund requests.
- `[usp_FEE_StudentEligibility_GetStatus.sql:fee.usp_FEE_StudentEligibility_GetStatus]`: Evaluates `IsCleared` (`BIT`) checking pending/partial demand balances and uncleared/bounced cheques.

## Invariants
- All 15 procedures enforce `SET NOCOUNT ON`; all 10 mutating procedures enforce `SET XACT_ABORT ON`.
- `usp_FEE_Payment_Record`, `usp_FEE_Payment_UpdateChequeStatus`, `usp_FEE_Concession_Review`, and `usp_FEE_Webhook_ProcessPayment` execute inside `BEGIN TRAN` with `WITH (UPDLOCK, HOLDLOCK)`.
- `usp_FEE_Payment_Record` sets `ClearanceStatus = 'PendingClearance'` for `Cheque` mode without crediting `PaidAmountInr` until `usp_FEE_Payment_UpdateChequeStatus` clears it.
- `usp_FEE_Webhook_ProcessPayment` prevents duplicate settlement using `WebhookEventId` (`IsDuplicate = 1`) and caps `PaidAmountInr` at `AmountInr - ConcessionAmountInr`.
- `usp_FEE_StudentDemand_CreateFromService` deduplicates by `(SourceModule, SourceRecordId, StudentId)`; `usp_FEE_Demand_GenerateForTerm` deduplicates by `(AcademicYearId, SemesterNumber, StudentId, FeeHeadCode, SourceModule = 'Structure')`.

## Side Effects
- Mutates `fee.FeeStructures`, `fee.StudentFeeDemands`, `fee.FeePayments`, `fee.FeeConcessions`, `fee.FeeRefunds`, and `fee.ProcessedWebhooks`, and increments `fee.SeqReceiptNumber` in write/payment procedures.
- Read-only SELECT only: `usp_FEE_Concession_List`, `usp_FEE_Demand_List`, `usp_FEE_Payment_List`, `usp_FEE_Refund_List`, `usp_FEE_Structure_List`, `usp_FEE_StudentEligibility_GetStatus`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
