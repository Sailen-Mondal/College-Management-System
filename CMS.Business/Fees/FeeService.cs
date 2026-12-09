// Author: Anushka
// Date: 2026-12-03
// Purpose: Fees & Finance business logic implementing receipts, HMAC webhook verification, cheque clearance, Tally XML, and Sprint 3/4 gateways.

using System.Globalization;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Fees;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Students;
using CMS.Models.Common;
using CMS.Models.Fees;
using Microsoft.Extensions.Options;

namespace CMS.Business.Fees
{
    public sealed class FeeService : IFeeService
    {
        private readonly IFeeRepository _repository;
        private readonly IPdfDocumentRenderer _pdfRenderer;
        private readonly IExcelExporter _excelExporter;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly FeeOptions _options;
        private readonly IMasterDataRepository? _masterDataRepository;
        private readonly IStudentRepository? _studentRepository;
        private readonly INotificationDispatcher? _notificationDispatcher;

        public FeeService(
            IFeeRepository repository,
            IPdfDocumentRenderer pdfRenderer,
            IExcelExporter excelExporter,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            IOptions<FeeOptions>? options = null,
            IMasterDataRepository? masterDataRepository = null,
            IStudentRepository? studentRepository = null,
            INotificationDispatcher? notificationDispatcher = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(pdfRenderer);
            ArgumentNullException.ThrowIfNull(excelExporter);

            _repository = repository;
            _pdfRenderer = pdfRenderer;
            _excelExporter = excelExporter;
            _currentUser = currentUser;
            _auditService = auditService;
            _options = options?.Value ?? new FeeOptions();
            _masterDataRepository = masterDataRepository;
            _studentRepository = studentRepository;
            _notificationDispatcher = notificationDispatcher;
        }

        public Task<IReadOnlyList<FeeStructureDto>> ListStructuresAsync(long? academicYearId = null, long? programId = null, CancellationToken cancellationToken = default)
            => _repository.ListStructuresAsync(academicYearId, programId, cancellationToken);

        public async Task<long> UpsertStructureAsync(UpsertFeeStructureRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAccountantOrAdmin();
            var id = await _repository.UpsertStructureAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT_STRUCTURE", "fee.FeeStructures", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<StudentFeeDemandDto>> ListDemandsAsync(long? academicYearId = null, long? studentId = null, string? demandStatus = null, bool overdueOnly = false, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardScope(studentId);
            return _repository.ListDemandsAsync(academicYearId, studentId, demandStatus, overdueOnly, cancellationToken);
        }

        public async Task<int> GenerateTermDemandsAsync(GenerateTermDemandsRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAccountantOrAdmin();
            var generated = await _repository.GenerateTermDemandsAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("GENERATE_DEMANDS", "fee.StudentFeeDemands", request.ProgramId, new { request.AcademicYearId, request.SemesterNumber, Generated = generated }, cancellationToken).ConfigureAwait(false);
            return generated;
        }

        public Task<ServiceFeeDemandResult> CreateDemandFromServiceAsync(ServiceFeeDemandRequest request, CancellationToken cancellationToken = default)
            => _repository.CreateDemandFromServiceAsync(request, cancellationToken);

        public async Task<FeeDuesEligibilityResult> CheckStudentEligibilityAsync(long studentId, long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            var scoped = EnforceStudentOrWardScope(studentId);
            return await _repository.CheckStudentEligibilityAsync(scoped ?? studentId, academicYearId, cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<FeeConcessionDto>> ListConcessionsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardScope(studentId);
            return _repository.ListConcessionsAsync(studentId, status, cancellationToken);
        }

        public async Task<long> CreateConcessionAsync(CreateConcessionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAccountantOrAdmin();
            var id = await _repository.CreateConcessionAsync(request, cancellationToken).ConfigureAwait(false);
            if (id <= 0)
            {
                throw new KeyNotFoundException($"Fee demand {request.DemandId} was not found.");
            }
            await TryAuditAsync("CREATE_CONCESSION", "fee.FeeConcessions", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<int> ReviewConcessionAsync(long concessionId, ReviewConcessionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureApprover();
            var normalized = char.ToUpperInvariant(request.Status.Trim()[0]) + request.Status.Trim()[1..].ToLowerInvariant();
            var updated = await _repository.ReviewConcessionAsync(concessionId, normalized, _currentUser?.UserId ?? 0, cancellationToken).ConfigureAwait(false);
            if (updated == 0)
            {
                throw new InvalidOperationException("Concession request not found or already reviewed.");
            }
            await TryAuditAsync("REVIEW_CONCESSION", "fee.FeeConcessions", concessionId, request, cancellationToken).ConfigureAwait(false);
            return updated;
        }

        public Task<IReadOnlyList<FeePaymentDto>> ListPaymentsAsync(long? studentId = null, string? clearanceStatus = null, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardScope(studentId);
            return _repository.ListPaymentsAsync(studentId, clearanceStatus, null, null, cancellationToken);
        }

        public async Task<RecordFeePaymentResultDto> RecordPaymentAsync(RecordFeePaymentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.PaymentMode)
                || !FeeConstants.PaymentModes.Contains(request.PaymentMode, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("PaymentMode must be Online, Cash, Cheque, or DD.", nameof(request));
            }

            await EnsureCanRecordPaymentAsync(request, cancellationToken).ConfigureAwait(false);

            var res = await _repository.RecordPaymentAsync(request, _currentUser?.UserId, cancellationToken).ConfigureAwait(false);
            if (res.ResultCode == -1)
            {
                throw new KeyNotFoundException(res.ResultMessage);
            }
            if (res.ResultCode != 0)
            {
                throw new InvalidOperationException(res.ResultMessage);
            }

            await TryAuditAsync("RECORD_PAYMENT", "fee.FeePayments", res.PaymentId ?? 0, new { res.ReceiptNo, request.AmountInr, request.PaymentMode }, cancellationToken).ConfigureAwait(false);
            return res;
        }

        public async Task<int> UpdateChequeStatusAsync(long paymentId, UpdateChequeStatusRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAccountantOrAdmin();

            if (!FeeConstants.ChequeStates.Contains(request.ClearanceStatus, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("ClearanceStatus must be Cleared or Bounced.", nameof(request));
            }

            var normalized = char.ToUpperInvariant(request.ClearanceStatus.Trim()[0]) + request.ClearanceStatus.Trim()[1..].ToLowerInvariant();
            var rows = await _repository.UpdateChequeStatusAsync(paymentId, normalized, request.BouncePenaltyInr, cancellationToken).ConfigureAwait(false);
            if (rows == 0)
            {
                throw new InvalidOperationException("Payment not found or is not awaiting cheque clearance.");
            }
            await TryAuditAsync("CHEQUE_" + normalized.ToUpperInvariant(), "fee.FeePayments", paymentId, request, cancellationToken).ConfigureAwait(false);
            return rows;
        }

        public async Task<WebhookProcessResultDto> ProcessVerifiedWebhookAsync(string rawBody, string signatureHeader, PaymentWebhookPayload payload, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(payload);
            var isUnconfigured = string.IsNullOrWhiteSpace(_options.WebhookSecret)
                || _options.WebhookSecret.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase)
                || (!_options.AllowNonProdFallbackSecret
                    && string.Equals(_options.WebhookSecret, "CMS_Dev_Webhook_Hmac_Secret", StringComparison.Ordinal));
            if (isUnconfigured && !_options.AllowNonProdFallbackSecret)
            {
                throw new InvalidOperationException("Fees:WebhookSecret must be configured in Production.");
            }
            var secret = string.IsNullOrWhiteSpace(_options.WebhookSecret) ? "CMS_Dev_Webhook_Hmac_Secret" : _options.WebhookSecret;

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var computed = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody ?? string.Empty))).ToLowerInvariant();
            var supplied = (signatureHeader ?? string.Empty).Trim().ToLowerInvariant();

            if (computed.Length != supplied.Length
                || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(computed), Encoding.UTF8.GetBytes(supplied)))
            {
                throw new UnauthorizedAccessException("Invalid payment webhook HMAC signature.");
            }

            var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawBody ?? string.Empty)));
            var result = await _repository.ProcessWebhookPaymentAsync(payload.EventId, payload.GatewayName, payloadHash, payload.DemandId, payload.AmountInr, payload.OrderId, payload.PaymentId, cancellationToken).ConfigureAwait(false);
            if (result.IsDuplicate == -1)
            {
                throw new KeyNotFoundException($"Demand {payload.DemandId} referenced by webhook was not found.");
            }
            return result;
        }

        public async Task<byte[]> RenderReceiptPdfAsync(long paymentId, CancellationToken cancellationToken = default)
        {
            var payments = await _repository.ListPaymentsAsync(studentId: EnforceStudentOrWardScope(null), cancellationToken: cancellationToken).ConfigureAwait(false);
            var p = payments.FirstOrDefault(x => x.PaymentId == paymentId)
                ?? throw new KeyNotFoundException($"Fee receipt payment {paymentId} was not found.");

            var institutionName = await ResolveInstitutionNameAsync(cancellationToken).ConfigureAwait(false);
            return _pdfRenderer.RenderDocument(new PdfDocumentRequest
            {
                Title = "Official Fee Payment Receipt",
                Subtitle = $"Receipt No: {p.ReceiptNo} | Date: {p.PaidAtUtc:dd-MMM-yyyy}",
                InstitutionName = institutionName,
                GeneratedBy = _currentUser?.Username ?? "Accounts Counter",
                BodyParagraphs = new[]
                {
                    $"Received with thanks INR {p.AmountInr:N2} from {p.StudentName} ({p.EnrolmentNo}) via {p.PaymentMode} ({p.ClearanceStatus}) towards {p.FeeHeadCode} ({p.DemandNo})."
                },
                Columns = new[] { "Receipt No", "Demand No", "Mode", "Status", "Amount (INR)" },
                Rows = new[]
                {
                    new[] { p.ReceiptNo, p.DemandNo, p.PaymentMode, p.ClearanceStatus, p.AmountInr.ToString("N2", CultureInfo.InvariantCulture) }
                },
                FooterNote = "Computer-generated fee receipt. Valid subject to realization of cheque/instrument."
            });
        }

        public Task<IReadOnlyList<FeeRefundDto>> ListRefundsAsync(long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardScope(studentId);
            return _repository.ListRefundsAsync(studentId, status, cancellationToken);
        }

        public async Task<long> CreateRefundAsync(CreateRefundRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAccountantOrAdmin();
            var id = await _repository.SaveOrReviewRefundAsync(null, request.PaymentId, request.AmountInr, request.Reason, "Pending", null, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("CREATE_REFUND", "fee.FeeRefunds", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<long> ReviewRefundAsync(long refundId, ReviewConcessionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureApprover();
            var id = await _repository.SaveOrReviewRefundAsync(refundId, null, 0m, null, request.Status, _currentUser?.UserId, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("REVIEW_REFUND", "fee.FeeRefunds", refundId, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<int> SendDueRemindersAsync(long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            EnsureAccountantOrAdmin();
            var overdueDemands = await _repository.ListDemandsAsync(academicYearId, null, null, true, cancellationToken).ConfigureAwait(false);
            var openOverdue = overdueDemands
                .Where(d => d.BalanceInr > 0m
                    && !string.Equals(d.DemandStatus, "Paid", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(d.DemandStatus, "Waived", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(d.DemandStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .GroupBy(d => d.StudentId)
                .ToList();

            var notifiedCount = 0;
            if (_notificationDispatcher != null && openOverdue.Count > 0)
            {
                foreach (var group in openOverdue)
                {
                    var sample = group.First();
                    var totalBalance = group.Sum(x => x.BalanceInr);
                    var demandNos = string.Join(", ", group.Select(x => x.DemandNo));
                    var student = _studentRepository != null
                        ? await _studentRepository.GetStudentByIdAsync(group.Key, null, cancellationToken).ConfigureAwait(false)
                        : null;

                    var body = $"Fee reminder for {sample.StudentName} ({sample.EnrolmentNo}): Overdue balance INR {totalBalance:N2} against demand(s) {demandNos}. Please clear dues at the earliest.";
                    var payloadJson = JsonSerializer.Serialize(new
                    {
                        studentId = group.Key,
                        enrolmentNo = sample.EnrolmentNo,
                        studentName = sample.StudentName,
                        totalBalanceInr = totalBalance,
                        overdueCount = group.Count(),
                        demandNos,
                        body
                    });

                    var sentAny = false;
                    if (!string.IsNullOrWhiteSpace(student?.Email))
                    {
                        await _notificationDispatcher.EnqueueAsync(
                            new NotificationDispatchRequest
                            {
                                JobType = "FEE_DUE_REMINDER",
                                Channel = "EMAIL",
                                Recipient = student.Email,
                                Subject = $"Fee Due Reminder: INR {totalBalance:N2} Overdue",
                                PayloadJson = payloadJson,
                                CorrelationId = _currentUser?.CorrelationId
                            },
                            cancellationToken).ConfigureAwait(false);
                        sentAny = true;
                    }

                    if (!string.IsNullOrWhiteSpace(student?.Mobile))
                    {
                        await _notificationDispatcher.EnqueueAsync(
                            new NotificationDispatchRequest
                            {
                                JobType = "FEE_DUE_REMINDER",
                                Channel = "SMS",
                                Recipient = student.Mobile,
                                Subject = "Fee Due Reminder",
                                PayloadJson = payloadJson,
                                CorrelationId = _currentUser?.CorrelationId
                            },
                            cancellationToken).ConfigureAwait(false);
                        sentAny = true;
                    }

                    if (!sentAny)
                    {
                        await _notificationDispatcher.EnqueueAsync(
                            new NotificationDispatchRequest
                            {
                                JobType = "FEE_DUE_REMINDER",
                                Channel = "IN_APP",
                                Recipient = group.Key.ToString(CultureInfo.InvariantCulture),
                                Subject = $"Fee Due Reminder: INR {totalBalance:N2} Overdue",
                                PayloadJson = payloadJson,
                                CorrelationId = _currentUser?.CorrelationId
                            },
                            cancellationToken).ConfigureAwait(false);
                    }

                    notifiedCount++;
                }
            }

            await TryAuditAsync("SEND_DUE_REMINDERS", "fee.StudentFeeDemands", academicYearId ?? 0, new { academicYearId, studentsMatched = openOverdue.Count, notifiedCount }, cancellationToken).ConfigureAwait(false);
            return notifiedCount;
        }

        public async Task<byte[]> ExportOutstandingExcelAsync(long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            EnsureAccountantOrAdmin();
            var allRows = await _repository.ListDemandsAsync(academicYearId, null, null, false, cancellationToken).ConfigureAwait(false);
            var rows = allRows
                .Where(d => d.BalanceInr > 0m
                    && !string.Equals(d.DemandStatus, "Paid", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(d.DemandStatus, "Waived", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(d.DemandStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .ToList();
            return _excelExporter.Export(new ExcelExportRequest
            {
                SheetName = "Fee_Demands_Outstanding",
                Title = "Student Fee Demands and Outstanding Balances (INR)",
                Headers = new[] { "DemandNo", "EnrolmentNo", "StudentName", "Head", "Source", "AmountINR", "ConcessionINR", "PaidINR", "BalanceINR", "Status" },
                Rows = rows.Select(d => (IReadOnlyList<object?>)new object?[]
                {
                    d.DemandNo, d.EnrolmentNo, d.StudentName, d.FeeHeadCode, d.SourceModule, d.AmountInr, d.ConcessionAmountInr, d.PaidAmountInr, d.BalanceInr, d.DemandStatus
                }).ToList()
            });
        }

        public async Task<string> ExportTallyXmlAsync(DateTime? fromDate = null, DateTime? toDate = null, CancellationToken cancellationToken = default)
        {
            EnsureAccountantOrAdmin();
            var payments = await _repository.ListPaymentsAsync(null, "Cleared", fromDate, toDate, cancellationToken).ConfigureAwait(false);
            var sb = new StringBuilder();
            sb.AppendLine("<ENVELOPE><HEADER><TALLYREQUEST>Import Data</TALLYREQUEST></HEADER><BODY><IMPORTDATA><REQUESTDESC><REPORTNAME>Vouchers</REPORTNAME></REQUESTDESC><REQUESTDATA>");
            foreach (var p in payments)
            {
                var voucherDate = p.PaidAtUtc.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                sb.Append("<TALLYMESSAGE><VOUCHER REMOTEID=\"").Append(SecurityElement.Escape(p.ReceiptNo)).Append("\" VCHTYPE=\"Receipt\" ACTION=\"Create\">");
                sb.Append("<DATE>").Append(voucherDate).Append("</DATE>");
                sb.Append("<VOUCHERNUMBER>").Append(SecurityElement.Escape(p.ReceiptNo)).Append("</VOUCHERNUMBER>");
                sb.Append("<PARTYLEDGERNAME>").Append(SecurityElement.Escape($"{p.EnrolmentNo} - {p.StudentName}")).Append("</PARTYLEDGERNAME>");
                sb.Append("<NARRATION>").Append(SecurityElement.Escape($"{p.FeeHeadCode} ({p.PaymentMode})")).Append("</NARRATION>");
                sb.Append("<ALLLEDGERENTRIES.LIST><LEDGERNAME>").Append(SecurityElement.Escape(p.FeeCategory)).Append(" Fees</LEDGERNAME><AMOUNT>").Append(p.AmountInr.ToString("F2", CultureInfo.InvariantCulture)).Append("</AMOUNT></ALLLEDGERENTRIES.LIST>");
                sb.AppendLine("</VOUCHER></TALLYMESSAGE>");
            }
            sb.AppendLine("</REQUESTDATA></IMPORTDATA></BODY></ENVELOPE>");
            return sb.ToString();
        }

        private async Task<string> ResolveInstitutionNameAsync(CancellationToken cancellationToken)
        {
            if (_masterDataRepository == null)
            {
                return "Vidyasagar Institute of Technology and Management";
            }

            var profile = await _masterDataRepository.GetInstitutionProfileAsync(cancellationToken).ConfigureAwait(false);
            return !string.IsNullOrWhiteSpace(profile?.InstitutionName)
                ? profile.InstitutionName
                : "Vidyasagar Institute of Technology and Management";
        }

        private void EnsureAccountantOrAdmin()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }
            if (!_currentUser.HasAnyRole(SecurityConstants.ACCOUNTANT, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Accountant or Admin role is required for Fees and Finance operations.");
            }
        }

        private async Task EnsureCanRecordPaymentAsync(RecordFeePaymentRequest request, CancellationToken cancellationToken)
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required to record payment.");
            }

            if (_currentUser.HasAnyRole(SecurityConstants.ACCOUNTANT, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                return;
            }

            if (_currentUser.HasAnyRole(SecurityConstants.STUDENT, SecurityConstants.PARENT))
            {
                if (!string.Equals(request.PaymentMode, "Online", StringComparison.OrdinalIgnoreCase))
                {
                    throw new UnauthorizedAccessException("Students and parents may only submit Online fee payments.");
                }

                if (_currentUser.IsInRole(SecurityConstants.STUDENT))
                {
                    if (!_currentUser.StudentId.HasValue)
                    {
                        throw new UnauthorizedAccessException("Student context missing.");
                    }

                    var ownDemands = await _repository.ListDemandsAsync(null, _currentUser.StudentId.Value, null, false, cancellationToken).ConfigureAwait(false);
                    if (!ownDemands.Any(d => d.DemandId == request.DemandId))
                    {
                        throw new UnauthorizedAccessException("Students may only pay their own fee demands.");
                    }

                    return;
                }

                if (_currentUser.WardStudentIds.Count == 0)
                {
                    throw new UnauthorizedAccessException("Parent ward mapping missing.");
                }

                var allDemands = await _repository.ListDemandsAsync(null, null, null, false, cancellationToken).ConfigureAwait(false);
                if (!allDemands.Any(d => d.DemandId == request.DemandId && _currentUser.WardStudentIds.Contains(d.StudentId)))
                {
                    throw new UnauthorizedAccessException("Parents may only pay fee demands for their linked wards.");
                }

                return;
            }

            throw new UnauthorizedAccessException("Accountant or Admin role is required for Fees and Finance operations.");
        }

        private void EnsureApprover()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }
            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Principal, Registrar, or Super Admin approval is required.");
            }
        }

        private long? EnforceStudentOrWardScope(long? requestedStudentId)
        {
            if (_currentUser == null || !_currentUser.IsAuthenticated)
            {
                return requestedStudentId;
            }
            if (_currentUser.HasAnyRole(SecurityConstants.ACCOUNTANT, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.EXAM_CONTROLLER))
            {
                return requestedStudentId;
            }
            if (_currentUser.IsInRole(SecurityConstants.STUDENT))
            {
                if (!_currentUser.StudentId.HasValue)
                {
                    throw new UnauthorizedAccessException("Student context missing.");
                }
                if (requestedStudentId.HasValue && requestedStudentId.Value != _currentUser.StudentId.Value)
                {
                    throw new UnauthorizedAccessException("Students may only access their own fee records.");
                }
                return _currentUser.StudentId.Value;
            }
            if (_currentUser.IsInRole(SecurityConstants.PARENT))
            {
                if (_currentUser.WardStudentIds.Count == 0)
                {
                    throw new UnauthorizedAccessException("Parent ward mapping missing.");
                }
                if (requestedStudentId.HasValue && !_currentUser.WardStudentIds.Contains(requestedStudentId.Value))
                {
                    throw new UnauthorizedAccessException("Parents may only access linked ward fee records.");
                }
                return requestedStudentId ?? _currentUser.WardStudentIds[0];
            }
            throw new UnauthorizedAccessException("Authorized role required for fee records.");
        }

        private async Task TryAuditAsync(string action, string entityName, long entityId, object payload, CancellationToken cancellationToken)
        {
            if (_auditService == null)
            {
                return;
            }
            await _auditService.WriteAsync(
                new AuditLogWriteRequest
                {
                    UserId = _currentUser?.UserId,
                    Action = action,
                    EntityName = entityName,
                    EntityId = entityId.ToString(CultureInfo.InvariantCulture),
                    NewValuesJson = JsonSerializer.Serialize(payload),
                    IpAddress = _currentUser?.IpAddress,
                    CorrelationId = _currentUser?.CorrelationId
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
