# Fees Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 09 Fees and Finance, exposing fee structures, term demand generation, dues eligibility checks, concessions, counter payments, cheque status updates, PDF receipts, Razorpay HMAC webhook processing, and Excel/Tally XML exports.

## Interface
- `[FeesController.cs:FeesController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/fees")]`; constructor `FeesController(IFeeService service, IServiceProvider serviceProvider)`.
- `[FeesController.cs:ListStructures]` - `[HttpGet("structures")]`; lists fee structures.
- `[FeesController.cs:UpsertStructure]` - `[HttpPost("structures")]`; creates or updates a fee structure.
- `[FeesController.cs:ListDemands]` - `[HttpGet("demands")]`; lists fee demands.
- `[FeesController.cs:GenerateDemands]` - `[HttpPost("demands/generate")]`; generates term fee demands.
- `[FeesController.cs:GetEligibility]` - `[HttpGet("eligibility/{studentId:long}")]`; checks student fee dues eligibility.
- `[FeesController.cs:ListConcessions]` - `[HttpGet("concessions")]`; lists fee concessions.
- `[FeesController.cs:CreateConcession]` - `[HttpPost("concessions")]`; creates a concession request.
- `[FeesController.cs:ReviewConcession]` - `[HttpPost("concessions/{concessionId:long}/review")]`; reviews a concession request.
- `[FeesController.cs:ListPayments]` - `[HttpGet("payments")]`; lists fee payments.
- `[FeesController.cs:RecordPayment]` - `[HttpPost("payments")]`; records a counter fee payment.
- `[FeesController.cs:UpdateChequeStatus]` - `[HttpPost("payments/{paymentId:long}/cheque-status")]`; updates cheque clearance status.
- `[FeesController.cs:DownloadReceiptPdf]` - `[HttpGet("payments/{paymentId:long}/receipt")]`; downloads a payment receipt PDF.
- `[FeesController.cs:HandleRazorpayWebhook]` - `[AllowAnonymous]`, `[HttpPost("webhook/razorpay")]`; processes Razorpay payment webhook callbacks.
- `[FeesController.cs:ExportOutstanding]` - `[HttpGet("export/outstanding")]`; exports outstanding dues as `.xlsx`.
- `[FeesController.cs:ExportTallyXml]` - `[HttpGet("export/tally-xml")]`; exports fee vouchers as Tally `.xml`.
- `[FeesValidators.cs:UpsertFeeStructureValidator]` - `AbstractValidator<UpsertFeeStructureRequest>` enforcing `AcademicYearId > 0`, `ProgramId > 0`, `SemesterNumber` (1..12), `FeeHeadCode` (non-empty, max 32), `FeeHeadName` (non-empty, max 150), and `AmountInr > 0`.
- `[FeesValidators.cs:RecordFeePaymentValidator]` - `AbstractValidator<RecordFeePaymentRequest>` enforcing `DemandId > 0`, `AmountInr > 0`, and `PaymentMode` in `FeeConstants.PaymentModes`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` guards all endpoints except `HandleRazorpayWebhook` (`[AllowAnonymous]`).
- `ListDemands` defaults `overdueOnly` to `false`.
- `ReviewConcession`, `RecordPayment`, and `UpdateChequeStatus` catch `InvalidOperationException` and return HTTP 409 Conflict (`"Concession Review Conflict"`, `"Payment Conflict"`, `"Cheque Status Conflict"`) via `ApiEnvelope<T>.Fail`.
- `HandleRazorpayWebhook` reads the raw UTF-8 `Request.Body`, extracts `X-Razorpay-Signature` header (defaulting to `string.Empty`), deserializes with `JsonSerializerDefaults.Web` (throwing `ArgumentException` if null), and catches `UnauthorizedAccessException` to return HTTP 401 Unauthorized (`"Invalid Signature"`).
- `UpsertStructure` and `RecordPayment` resolve optional `IValidator<T>` from `IServiceProvider` and invoke `ValidateAndThrowAsync`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates all fee, demand, concession, payment, receipt, webhook, and export operations to `IFeeService`.
- `HandleRazorpayWebhook` reads the incoming `HttpContext.Request.Body` stream.
- `DownloadReceiptPdf`, `ExportOutstanding`, and `ExportTallyXml` return binary file downloads (`cms-fee-receipt-{paymentId}.pdf`, `cms-fees-outstanding.xlsx`, `cms-tally-vouchers.xml`).
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
