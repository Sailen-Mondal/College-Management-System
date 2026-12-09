// Author: Anushka
// Date: 2026-12-03
// Purpose: Admissions business service implementing upload checks, Open-First quota merit waterfall, scrutiny transitions, and SIS auto-enrolment.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Admissions;
using CMS.Models.Admissions;
using CMS.Models.Common;

namespace CMS.Business.Admissions
{
    public sealed class AdmissionsService : IAdmissionsService
    {
        private const long MaxDocumentBytes = 2 * 1024 * 1024;

        private readonly IAdmissionsRepository _repository;
        private readonly IFileStorageService _fileStorage;
        private readonly IAntivirusScanner _scanner;
        private readonly IStudentEnrolmentService _studentEnrolmentService;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly INotificationDispatcher? _notificationDispatcher;

        public AdmissionsService(
            IAdmissionsRepository repository,
            IFileStorageService fileStorage,
            IAntivirusScanner scanner,
            IStudentEnrolmentService studentEnrolmentService,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(fileStorage);
            ArgumentNullException.ThrowIfNull(scanner);
            ArgumentNullException.ThrowIfNull(studentEnrolmentService);

            _repository = repository;
            _fileStorage = fileStorage;
            _scanner = scanner;
            _studentEnrolmentService = studentEnrolmentService;
            _currentUser = currentUser;
            _auditService = auditService;
            _notificationDispatcher = notificationDispatcher;
        }

        public Task<IReadOnlyList<AdmissionCycleDto>> ListCyclesAsync(long? academicYearId = null, bool? activeOnly = true, CancellationToken cancellationToken = default)
            => _repository.ListCyclesAsync(academicYearId, activeOnly, cancellationToken);

        public async Task<long> UpsertCycleAsync(UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAdmissionsStaff();

            if (request.GeneralSeats + request.ObcNclSeats + request.ScSeats + request.StSeats + request.EwsSeats > request.TotalIntake)
            {
                throw new ArgumentException("Sum of category quota seats cannot exceed TotalIntake.", nameof(request));
            }

            var id = await _repository.UpsertCycleAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.CycleId.HasValue ? "UPDATE" : "CREATE", "adm.AdmissionCycles", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<AdmissionApplicationDto>> ListApplicationsAsync(long? cycleId = null, long? programId = null, string? scrutinyStatus = null, string? category = null, string? searchTerm = null, CancellationToken cancellationToken = default)
        {
            EnsureAdmissionsReader();
            return _repository.ListApplicationsAsync(cycleId, programId, scrutinyStatus, category, searchTerm, cancellationToken);
        }

        public async Task<AdmissionApplicationDto> TrackApplicationAsync(string applicationNo, string mobile, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(applicationNo) || string.IsNullOrWhiteSpace(mobile))
            {
                throw new ArgumentException("Both ApplicationNo and Mobile are required to track status.");
            }

            string normalizedMobile = AdmissionsValidationRules.IsValidMobile(mobile)
                ? AdmissionsValidationRules.NormalizeMobile(mobile)
                : mobile.Trim();

            var app = await _repository.GetApplicationAsync(null, applicationNo.Trim().ToUpperInvariant(), normalizedMobile, cancellationToken).ConfigureAwait(false);
            return app ?? throw new KeyNotFoundException("Matching application was not found.");
        }

        public async Task<SubmitApplicationResultDto> SubmitApplicationAsync(SubmitApplicationRequest request, CancellationToken cancellationToken = default)
        {
            AdmissionsValidationRules.NormalizeAndValidateSubmitRequest(request);

            var result = await _repository.SubmitApplicationAsync(request, cancellationToken).ConfigureAwait(false);
            if (result.ResultCode != 0)
            {
                throw new KeyNotFoundException(result.ResultMessage);
            }

            if (_notificationDispatcher != null && !string.IsNullOrWhiteSpace(request.Email))
            {
                await _notificationDispatcher.EnqueueAsync(
                    new NotificationDispatchRequest
                    {
                        JobType = "ADM_STAGE_UPDATE",
                        Channel = "EMAIL",
                        Recipient = request.Email,
                        Subject = $"Application Received - {result.ApplicationNo}",
                        PayloadJson = JsonSerializer.Serialize(new
                        {
                            Body = $"Dear {request.FullName}, we have received your admission application {result.ApplicationNo}. Track your application status anytime on the Admissions Portal.",
                            result.ApplicationNo,
                            Stage = "Submitted",
                            request.FullName
                        }),
                        CorrelationId = _currentUser?.CorrelationId
                    },
                    cancellationToken).ConfigureAwait(false);
            }

            return result;
        }

        public async Task<long> UploadDocumentAsync(long applicationId, string documentType, string originalFileName, string contentType, Stream contentStream, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(contentStream);
            if (!AdmissionsConstants.DocumentTypes.Contains(documentType, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("DocumentType must be Photo, Marksheet12th, IdProof, or CategoryCert.", nameof(documentType));
            }

            var app = await _repository.GetApplicationAsync(applicationId, null, null, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Application {applicationId} was not found.");

            await using var buffer = new MemoryStream();
            await contentStream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (buffer.Length == 0 || buffer.Length > MaxDocumentBytes)
            {
                throw new ArgumentException("Uploaded document must be between 1 byte and 2 MB.", nameof(contentStream));
            }

            buffer.Position = 0;
            var scan = await _scanner.ScanAsync(buffer, originalFileName, cancellationToken).ConfigureAwait(false);
            if (!scan.IsClean)
            {
                throw new ArgumentException($"Document failed security validation ({scan.ThreatName ?? "Blocked"}).", nameof(originalFileName));
            }

            buffer.Position = 0;
            var stored = await _fileStorage.SaveAsync(buffer, originalFileName, contentType, $"adm-{app.ApplicationNo}", cancellationToken).ConfigureAwait(false);
            var docId = await _repository.AttachDocumentAsync(applicationId, documentType, stored.OriginalFileName, stored.StorageKey, stored.ContentType, stored.SizeBytes, stored.Sha256Hex, "Clean", cancellationToken).ConfigureAwait(false);

            await TryAuditAsync("UPLOAD_DOCUMENT", "adm.ApplicationDocuments", docId, new { applicationId, documentType, stored.SizeBytes }, cancellationToken).ConfigureAwait(false);
            return docId;
        }

        public async Task<int> RecordApplicationPaymentAsync(long applicationId, RecordApplicationPaymentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (string.IsNullOrWhiteSpace(request.PaymentReference))
            {
                throw new ArgumentException("PaymentReference is required.", nameof(request));
            }

            var updated = await _repository.RecordPaymentAsync(applicationId, request.PaymentReference.Trim(), cancellationToken).ConfigureAwait(false);
            if (updated == 0)
            {
                throw new KeyNotFoundException($"Application {applicationId} was not found.");
            }
            return updated;
        }

        public async Task<AdmissionApplicationDto> TransitionStageAsync(long applicationId, TransitionScrutinyStageRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureAdmissionsStaff();

            if (!AdmissionsConstants.ScrutinyStages.Contains(request.ToStatus, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid scrutiny stage.", nameof(request));
            }

            var app = await _repository.GetApplicationAsync(applicationId, null, null, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Application {applicationId} was not found.");

            long? enrolledStudentId = app.EnrolledStudentId;
            string? enrolmentNo = app.EnrolmentNo;

            if (string.Equals(request.ToStatus, "Admitted", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.Equals(app.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Application fee must be Paid before confirming admission.");
                }

                var enrolled = await _studentEnrolmentService.CreateOrGetFromAdmissionAsync(
                    new StudentEnrolmentContractRequest
                    {
                        ApplicationId = app.ApplicationId,
                        ApplicationNo = app.ApplicationNo,
                        AcademicYearId = app.AcademicYearId,
                        ProgramId = app.ProgramId,
                        SemesterNumber = 1,
                        FullName = app.FullName,
                        DateOfBirth = app.DateOfBirth,
                        Gender = app.Gender,
                        AdmissionCategory = app.AllocatedCategory ?? app.Category,
                        Email = app.Email,
                        Mobile = app.Mobile,
                        GuardianName = app.GuardianName,
                        GuardianMobile = app.GuardianMobile,
                        AddressLine = app.AddressLine,
                        City = app.City,
                        State = app.State
                    },
                    cancellationToken).ConfigureAwait(false);

                enrolledStudentId = enrolled.StudentId;
                enrolmentNo = enrolled.EnrolmentNo;
            }

            await _repository.UpdateStageAsync(applicationId, request.ToStatus, request.Remarks, _currentUser?.UserId, enrolledStudentId, enrolmentNo, cancellationToken).ConfigureAwait(false);

            if (_notificationDispatcher != null && !string.IsNullOrWhiteSpace(app.Email))
            {
                await _notificationDispatcher.EnqueueAsync(
                    new NotificationDispatchRequest
                    {
                        JobType = "ADM_STAGE_UPDATE",
                        Channel = "EMAIL",
                        Recipient = app.Email,
                        Subject = $"Admission Status Updated: {app.ApplicationNo} -> {request.ToStatus}",
                        PayloadJson = JsonSerializer.Serialize(new
                        {
                            Body = $"Dear {app.FullName}, your admission application {app.ApplicationNo} status has been updated to {request.ToStatus}." + (string.IsNullOrWhiteSpace(enrolmentNo) ? string.Empty : $" Enrolment No: {enrolmentNo}."),
                            app.ApplicationNo,
                            request.ToStatus,
                            EnrolmentNo = enrolmentNo
                        }),
                        CorrelationId = _currentUser?.CorrelationId
                    },
                    cancellationToken).ConfigureAwait(false);
            }

            await TryAuditAsync("SCRUTINY_" + request.ToStatus.ToUpperInvariant(), "adm.Applications", applicationId, new { request.ToStatus, enrolmentNo, request.Remarks }, cancellationToken).ConfigureAwait(false);

            return await _repository.GetApplicationAsync(applicationId, null, null, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Application {applicationId} was not found.");
        }

        public async Task<MeritGenerationResultDto> GenerateMeritListAsync(long cycleId, CancellationToken cancellationToken = default)
        {
            EnsureAdmissionsStaff();
            var cycles = await _repository.ListCyclesAsync(activeOnly: null, cancellationToken: cancellationToken).ConfigureAwait(false);
            var cycle = cycles.FirstOrDefault(c => c.CycleId == cycleId)
                ?? throw new KeyNotFoundException($"Admission cycle {cycleId} was not found.");

            var candidates = (await _repository.ListApplicationsAsync(cycleId: cycleId, cancellationToken: cancellationToken).ConfigureAwait(false))
                .Where(a => string.Equals(a.PaymentStatus, "Paid", StringComparison.OrdinalIgnoreCase)
                    && (string.Equals(a.ScrutinyStatus, "Verified", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(a.ScrutinyStatus, "Shortlisted", StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(a => a.MeritIndexScore)
                .ThenByDescending(a => a.EntranceScore)
                .ThenBy(a => a.ApplicationId)
                .ToList();

            var allocatedIds = new HashSet<long>();
            var rank = 1;
            var shortlisted = 0;

            // Open-first quota waterfall: General merit seats filled across all categories before reserved vertical buckets.
            var genRem = cycle.GeneralSeats;
            foreach (var app in candidates)
            {
                if (genRem <= 0)
                {
                    break;
                }
                await _repository.SaveMeritSlotAsync(app.ApplicationId, rank++, "General", true, _currentUser?.UserId, cancellationToken).ConfigureAwait(false);
                allocatedIds.Add(app.ApplicationId);
                genRem--;
                shortlisted++;
            }

            var buckets = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["OBC-NCL"] = cycle.ObcNclSeats,
                ["SC"] = cycle.ScSeats,
                ["ST"] = cycle.StSeats,
                ["EWS"] = cycle.EwsSeats
            };

            foreach (var app in candidates)
            {
                if (allocatedIds.Contains(app.ApplicationId))
                {
                    continue;
                }

                if (buckets.TryGetValue(app.Category, out var rem) && rem > 0)
                {
                    buckets[app.Category] = rem - 1;
                    await _repository.SaveMeritSlotAsync(app.ApplicationId, rank++, app.Category, true, _currentUser?.UserId, cancellationToken).ConfigureAwait(false);
                    allocatedIds.Add(app.ApplicationId);
                    shortlisted++;
                }
            }

            await TryAuditAsync("GENERATE_MERIT_LIST", "adm.AdmissionCycles", cycleId, new { Evaluated = candidates.Count, Shortlisted = shortlisted }, cancellationToken).ConfigureAwait(false);

            return new MeritGenerationResultDto
            {
                CycleId = cycleId,
                EvaluatedCount = candidates.Count,
                ShortlistedCount = shortlisted
            };
        }

        public Task<IReadOnlyList<AdmissionAnalyticsItemDto>> GetAnalyticsSummaryAsync(long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            EnsureAdmissionsReader();
            return _repository.GetAnalyticsSummaryAsync(academicYearId, cancellationToken);
        }

        private void EnsureAdmissionsReader()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required for admissions scrutiny.");
            }

            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD, SecurityConstants.ACCOUNTANT))
            {
                throw new UnauthorizedAccessException("Admissions Admin, Registrar, HOD, Principal, or Accountant role is required.");
            }
        }

        private void EnsureAdmissionsStaff()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required for admissions management.");
            }

            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD))
            {
                throw new UnauthorizedAccessException("Admissions Admin, Registrar, HOD, or Principal role is required.");
            }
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
