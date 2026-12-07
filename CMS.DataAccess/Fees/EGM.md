# CMS.DataAccess/Fees

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 09 Fees and Finance (`fee` schema), covering fee structures, term and service-originated demands, student financial clearance checks, concessions, payments, cheque clearance, idempotent gateway webhooks, and refunds.

## Interface
- `[IFeeRepository.cs:IFeeRepository]` - Repository contract exposing `ListStructuresAsync`, `UpsertStructureAsync`, `ListDemandsAsync`, `GenerateTermDemandsAsync`, `CreateDemandFromServiceAsync`, `CheckStudentEligibilityAsync`, `ListConcessionsAsync`, `CreateConcessionAsync`, `ReviewConcessionAsync`, `ListPaymentsAsync`, `RecordPaymentAsync`, `UpdateChequeStatusAsync`, `ProcessWebhookPaymentAsync`, `ListRefundsAsync`, and `SaveOrReviewRefundAsync`.
- `[SqlFeeRepository.cs:SqlFeeRepository]` - Sealed implementation executing `[fee].[usp_FEE_Structure_List]`, `[fee].[usp_FEE_Structure_Upsert]`, `[fee].[usp_FEE_Demand_List]`, `[fee].[usp_FEE_Demand_GenerateForTerm]`, `[fee].[usp_FEE_StudentDemand_CreateFromService]`, `[fee].[usp_FEE_StudentEligibility_GetStatus]`, `[fee].[usp_FEE_Concession_List]`, `[fee].[usp_FEE_Concession_Create]`, `[fee].[usp_FEE_Concession_Review]`, `[fee].[usp_FEE_Payment_List]`, `[fee].[usp_FEE_Payment_Record]`, `[fee].[usp_FEE_Payment_UpdateChequeStatus]`, `[fee].[usp_FEE_Webhook_ProcessPayment]`, `[fee].[usp_FEE_Refund_List]`, and `[fee].[usp_FEE_Refund_SaveOrReview]` via `ISqlHelper`.

## Invariants
- `SqlFeeRepository` requires a non-null `ISqlHelper` instance at construction.
- Request DTOs are checked for null via `ArgumentNullException.ThrowIfNull` on write operations.
- Date parameters (`DueDate`, `FromDate`, `ToDate`) are normalized via `.Date` with `SqlDbType.Date`.
- Fallback responses when single-row SPs return null: `CreateDemandFromServiceAsync` returns empty `ServiceFeeDemandResult`, `CheckStudentEligibilityAsync` returns `IsCleared = true`, `RecordPaymentAsync` returns `ResultCode = -1`, and `ProcessWebhookPaymentAsync` returns `IsDuplicate = -1`.

## Side Effects
- Reads and mutates fee structures, student fee demands, concessions, payment receipts, cheque clearance statuses, webhook deduplication logs, and refund records in the `[fee]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
