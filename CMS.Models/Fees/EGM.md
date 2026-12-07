# CMS.Models.Fees

## Overview
Defines dependency-free DTOs and static constants for Module 09 Fees and Finance (`FR-FEE-01..08`), covering fee structures, student fee demands, concessions, payments, cheque clearance/bounce tracking, payment gateway webhooks, and refunds.

## Interface
- `[FeeDtos.cs:FeeConstants]`: Static string arrays `FeeCategories` (`Tuition`, `Exam`, `Hostel`, `Transport`, `Library`, `Misc`), `PaymentModes` (`Online`, `Cash`, `Cheque`, `DD`), `ChequeStates` (`Cleared`, `Bounced`), and `ApprovalDecisions` (`Approved`, `Rejected`).
- `[FeeDtos.cs:FeeStructureDto]` and `[FeeDtos.cs:UpsertFeeStructureRequest]`: Fee head configuration per academic year, program, and semester (`FeeCategory = "Tuition"`, `InstallmentsAllowed = 1`, `LateFinePerDayInr = 25.00m`).
- `[FeeDtos.cs:StudentFeeDemandDto]` and `[FeeDtos.cs:GenerateTermDemandsRequest]`: Demand ledger and batch term demand generation contracts.
- `[FeeDtos.cs:FeeConcessionDto]`, `[FeeDtos.cs:CreateConcessionRequest]`, and `[FeeDtos.cs:ReviewConcessionRequest]`: Fee concession request and approval contracts.
- `[FeeDtos.cs:FeePaymentDto]`, `[FeeDtos.cs:RecordFeePaymentRequest]`, `[FeeDtos.cs:RecordFeePaymentResultDto]`, and `[FeeDtos.cs:UpdateChequeStatusRequest]`: Payment recording, receipt output, and cheque clearance/bounce updates (`BouncePenaltyInr = 500.00m`).
- `[FeeDtos.cs:PaymentWebhookPayload]` and `[FeeDtos.cs:WebhookProcessResultDto]`: Payment gateway webhook payload (`GatewayName = "Razorpay"`) and idempotent processing result (`IsDuplicate`, `PaymentId`, `ReceiptNo`).
- `[FeeDtos.cs:FeeRefundDto]` and `[FeeDtos.cs:CreateRefundRequest]`: Refund request and approval contracts.

## Invariants
- None (pure dependency-free POCOs and static constant arrays; no data annotations or runtime validation logic).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
