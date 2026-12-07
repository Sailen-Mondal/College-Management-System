# Fees (`CMS.Business/Fees`)

## Overview
Implements Module 09 (Fees and Finance, `FR-FEE-01..08`) and the cross-module `IFeeDuesGateway` and `IFeeDemandIssuer` contracts. Manages fee structures, term and cross-module fee demands, student dues eligibility, concessions and approvals, fee payments, cheque clearance/bounce workflows, HMAC-SHA256 payment gateway webhooks, PDF receipts, refunds, Excel outstanding reports, and Tally XML voucher exports.

## Interface
- `[IFeeService.cs:FeeOptions]`: Options POCO (`SectionName = "Fees"`) holding `WebhookSecret`.
- `[IFeeService.cs:IFeeService]`: Public contract extending `IFeeDuesGateway` and `IFeeDemandIssuer` (`ListStructuresAsync`, `UpsertStructureAsync`, `ListDemandsAsync`, `GenerateTermDemandsAsync`, `ListConcessionsAsync`, `CreateConcessionAsync`, `ReviewConcessionAsync`, `ListPaymentsAsync`, `RecordPaymentAsync`, `UpdateChequeStatusAsync`, `ProcessVerifiedWebhookAsync`, `RenderReceiptPdfAsync`, `ListRefundsAsync`, `CreateRefundAsync`, `ReviewRefundAsync`, `ExportOutstandingExcelAsync`, `ExportTallyXmlAsync`).
- `[FeeService.cs:FeeService]`: Sealed implementation of `IFeeService` taking `IFeeRepository`, `IPdfDocumentRenderer`, `IExcelExporter`, and optional `ICurrentUserContext`, `IAuditService`, and `IOptions<FeeOptions>`.
- Subdirectories: None.

## Invariants
- `[FeeService.cs:FeeService]`: Throws `ArgumentNullException` if `repository`, `pdfRenderer`, or `excelExporter` is null; defaults options to `new FeeOptions()`.
- `[FeeService.cs:EnsureAccountantOrAdmin]`: When authenticated, requires `ACCOUNTANT`, `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` for fee structures, demand generation, concession/refund creation, payment/cheque mutations, and financial exports.
- `[FeeService.cs:EnsureApprover]`: When authenticated, requires `SUPER_ADMIN`, `PRINCIPAL`, or `REGISTRAR` for `ReviewConcessionAsync` and `ReviewRefundAsync`.
- `[FeeService.cs:EnforceStudentOrWardScope]`: Restricts `STUDENT` to own `StudentId` and `PARENT` to `WardStudentIds` across demands, eligibility checks, concessions, payments, receipts, and refunds.
- `[FeeService.cs:RecordPaymentAsync]` / `[FeeService.cs:UpdateChequeStatusAsync]`: Validates `PaymentMode` against `FeeConstants.PaymentModes` (`Online`, `Cash`, `Cheque`, `DD`) and `ClearanceStatus` against `FeeConstants.ChequeStates` (`Cleared`, `Bounced`); maps repository `ResultCode == -1` to `KeyNotFoundException` and other non-zero codes to `InvalidOperationException`.
- `[FeeService.cs:ProcessVerifiedWebhookAsync]`: Verifies lowercase hex HMAC-SHA256 over `rawBody` against `signatureHeader` using `CryptographicOperations.FixedTimeEquals` (`UnauthorizedAccessException` on mismatch), computes SHA-256 payload hash, and throws `KeyNotFoundException` if `IsDuplicate == -1`.
- `[FeeService.cs:RenderReceiptPdfAsync]` / `[FeeService.cs:ExportTallyXmlAsync]`: `RenderReceiptPdfAsync` throws `KeyNotFoundException` if payment is missing or out of student scope; `ExportTallyXmlAsync` exports only `"Cleared"` payments and XML-escapes values with `SecurityElement.Escape`.

## Side Effects
- Database reads/writes through `IFeeRepository`.
- In-memory PDF receipt generation (`IPdfDocumentRenderer.RenderDocument`) and Excel export (`IExcelExporter.Export`).
- Audit trail writes via optional `IAuditService.WriteAsync` across structure, demand, concession, payment, cheque status, and refund operations.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
