// Author: Anushka
// Date: 2026-12-03
// Purpose: Implements targeted notices/circulars CRUD, role/dept/program/batch filtering, and optional outbox/in-app dispatch (FR-COM-01).

using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;

namespace CMS.Business.Communication
{
    public interface INoticeService
    {
        Task<IReadOnlyList<NoticeDto>> ListNoticesAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? academicYearId = null,
            string? roleCode = null,
            long? departmentId = null,
            long? programId = null,
            string? batchLabel = null,
            bool managementView = false,
            bool includeExpired = false,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default);

        Task<NoticeDto> GetNoticeByIdAsync(long noticeId, CancellationToken cancellationToken = default);

        Task<long> UpsertNoticeAsync(UpsertNoticeRequest request, CancellationToken cancellationToken = default);

        Task<int> UpdateNoticeStatusAsync(
            long noticeId,
            UpdateNoticeStatusRequest request,
            CancellationToken cancellationToken = default);
    }

    public sealed class NoticeService : INoticeService
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly INoticeRepository _repository;
        private readonly IInAppNotificationRepository? _inAppRepository;
        private readonly INotificationDispatcher? _notificationDispatcher;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;

        public NoticeService(
            INoticeRepository repository,
            IInAppNotificationRepository? inAppRepository = null,
            INotificationDispatcher? notificationDispatcher = null,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
            _inAppRepository = inAppRepository;
            _notificationDispatcher = notificationDispatcher;
            _currentUser = currentUser;
            _auditService = auditService;
        }

        public async Task<IReadOnlyList<NoticeDto>> ListNoticesAsync(
            string? status = null,
            string? category = null,
            string? priority = null,
            long? academicYearId = null,
            string? roleCode = null,
            long? departmentId = null,
            long? programId = null,
            string? batchLabel = null,
            bool managementView = false,
            bool includeExpired = false,
            string? searchTerm = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var normalizedCategory = CommunicationServiceHelpers.NormalizeOptionalAllowed(category, NoticeCategories.All, nameof(category));
            var normalizedPriority = CommunicationServiceHelpers.NormalizeOptionalAllowed(priority, NoticePriorities.All, nameof(priority));
            var normalizedStatus = CommunicationServiceHelpers.NormalizeOptionalAllowed(status, NoticeStatuses.All, nameof(status));

            if (!CommunicationServiceHelpers.IsAuthenticated(_currentUser))
            {
                return await _repository.ListNoticesAsync(
                    normalizedStatus,
                    normalizedCategory,
                    normalizedPriority,
                    academicYearId,
                    roleCode,
                    departmentId,
                    programId,
                    batchLabel,
                    matchTargetsOnly: !managementView,
                    includeExpired: includeExpired,
                    searchTerm: searchTerm,
                    maxRows: maxRows,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            if (managementView)
            {
                if (!CommunicationServiceHelpers.CanManageCommunication(_currentUser))
                {
                    throw new UnauthorizedAccessException("You are not authorized to access notice management.");
                }

                var effectiveDeptId = departmentId;
                if (!CommunicationServiceHelpers.IsAdminStaff(_currentUser) && _currentUser!.DepartmentId.HasValue)
                {
                    if (departmentId.HasValue && departmentId.Value != _currentUser.DepartmentId.Value)
                    {
                        throw new UnauthorizedAccessException("HOD can manage notices only within their assigned department.");
                    }

                    effectiveDeptId = _currentUser.DepartmentId.Value;
                }

                return await _repository.ListNoticesAsync(
                    normalizedStatus,
                    normalizedCategory,
                    normalizedPriority,
                    academicYearId,
                    roleCode,
                    effectiveDeptId,
                    programId,
                    batchLabel,
                    matchTargetsOnly: false,
                    includeExpired: includeExpired,
                    searchTerm: searchTerm,
                    maxRows: maxRows,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            if (CommunicationServiceHelpers.IsAdminStaff(_currentUser))
            {
                return await _repository.ListNoticesAsync(
                    normalizedStatus ?? NoticeStatuses.Published,
                    normalizedCategory,
                    normalizedPriority,
                    academicYearId,
                    roleCode,
                    departmentId,
                    programId,
                    batchLabel,
                    matchTargetsOnly: false,
                    includeExpired: includeExpired,
                    searchTerm: searchTerm,
                    maxRows: maxRows,
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            // Non-admin feed strictly enforces caller roles and department scope.
            var viewerRolesCsv = _currentUser!.RoleCodes.Count > 0
                ? string.Join(",", _currentUser.RoleCodes)
                : null;
            var viewerDeptId = departmentId;
            if (_currentUser.DepartmentId.HasValue)
            {
                if (departmentId.HasValue && departmentId.Value != _currentUser.DepartmentId.Value)
                {
                    throw new UnauthorizedAccessException("You cannot view notices targeted exclusively to another department.");
                }

                viewerDeptId = _currentUser.DepartmentId.Value;
            }

            return await _repository.ListNoticesAsync(
                NoticeStatuses.Published,
                normalizedCategory,
                normalizedPriority,
                academicYearId,
                viewerRolesCsv,
                viewerDeptId,
                programId,
                batchLabel,
                matchTargetsOnly: true,
                includeExpired: false,
                searchTerm: searchTerm,
                maxRows: maxRows,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }

        public async Task<NoticeDto> GetNoticeByIdAsync(long noticeId, CancellationToken cancellationToken = default)
        {
            if (noticeId <= 0)
            {
                throw new ArgumentException("Valid NoticeId is required.", nameof(noticeId));
            }

            var notice = await _repository.GetNoticeByIdAsync(noticeId, cancellationToken).ConfigureAwait(false);
            if (notice == null)
            {
                throw new KeyNotFoundException($"Notice {noticeId} was not found.");
            }

            EnsureCanViewNotice(notice);
            return notice;
        }

        public async Task<long> UpsertNoticeAsync(UpsertNoticeRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var title = CommunicationServiceHelpers.RequireText(request.Title, nameof(request.Title), 200);
            var body = CommunicationServiceHelpers.RequireText(request.Body, nameof(request.Body), 10000);
            var category = CommunicationServiceHelpers.NormalizeAllowed(request.Category, NoticeCategories.All, nameof(request.Category));
            var priority = CommunicationServiceHelpers.NormalizeAllowed(request.Priority, NoticePriorities.All, nameof(request.Priority));
            var status = CommunicationServiceHelpers.NormalizeAllowed(request.Status, NoticeStatuses.All, nameof(request.Status));

            if (request.ExpiresAtUtc.HasValue && request.ExpiresAtUtc.Value < DateTime.UtcNow.AddMinutes(-5) && status == NoticeStatuses.Published)
            {
                throw new ArgumentException("Published notices cannot expire in the past.", nameof(request));
            }

            var normalizedTargets = NormalizeTargets(request.Targets);

            if (CommunicationServiceHelpers.IsAuthenticated(_currentUser))
            {
                if (!CommunicationServiceHelpers.CanManageCommunication(_currentUser))
                {
                    throw new UnauthorizedAccessException("You are not authorized to publish or edit notices.");
                }

                if (request.NoticeId.HasValue && request.NoticeId.Value > 0)
                {
                    var existing = await _repository.GetNoticeByIdAsync(request.NoticeId.Value, cancellationToken).ConfigureAwait(false);
                    if (existing == null)
                    {
                        throw new KeyNotFoundException($"Notice {request.NoticeId.Value} was not found.");
                    }

                    EnsureHodCanManageNotice(existing);
                }

                EnsureHodTargetScope(normalizedTargets);
            }

            var sanitizedRequest = new UpsertNoticeRequest
            {
                NoticeId = request.NoticeId,
                NoticeNumber = CommunicationServiceHelpers.SafeTruncate(request.NoticeNumber, 40),
                Title = title,
                Category = category,
                Priority = priority,
                Summary = CommunicationServiceHelpers.SafeTruncate(request.Summary, 400),
                Body = body,
                IsPinned = request.IsPinned,
                Status = status,
                AcademicYearId = request.AcademicYearId,
                ExpiresAtUtc = request.ExpiresAtUtc,
                Targets = normalizedTargets,
                DispatchEmailOutbox = request.DispatchEmailOutbox,
                DispatchInAppNotification = request.DispatchInAppNotification,
                EmailRecipients = request.EmailRecipients ?? new List<string>()
            };

            var noticeId = await _repository.UpsertNoticeAsync(
                sanitizedRequest,
                _currentUser?.UserId,
                _currentUser?.Username,
                cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                request.NoticeId.HasValue ? "UPDATE_NOTICE" : "CREATE_NOTICE",
                "comm.Notices",
                noticeId,
                null,
                new { Title = title, Category = category, Priority = priority, Status = status, TargetCount = normalizedTargets.Count },
                cancellationToken).ConfigureAwait(false);

            if (status == NoticeStatuses.Published && (request.DispatchEmailOutbox || request.DispatchInAppNotification))
            {
                var hydrated = await _repository.GetNoticeByIdAsync(noticeId, cancellationToken).ConfigureAwait(false);
                if (hydrated != null)
                {
                    await DispatchNoticeNotificationsAsync(
                        hydrated,
                        request.DispatchEmailOutbox,
                        request.DispatchInAppNotification,
                        request.EmailRecipients,
                        cancellationToken).ConfigureAwait(false);
                }
            }

            return noticeId;
        }

        public async Task<int> UpdateNoticeStatusAsync(
            long noticeId,
            UpdateNoticeStatusRequest request,
            CancellationToken cancellationToken = default)
        {
            if (noticeId <= 0)
            {
                throw new ArgumentException("Valid NoticeId is required.", nameof(noticeId));
            }

            ArgumentNullException.ThrowIfNull(request);
            var newStatus = CommunicationServiceHelpers.NormalizeAllowed(request.NewStatus, NoticeStatuses.All, nameof(request.NewStatus));

            var existing = await _repository.GetNoticeByIdAsync(noticeId, cancellationToken).ConfigureAwait(false);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Notice {noticeId} was not found.");
            }

            if (CommunicationServiceHelpers.IsAuthenticated(_currentUser))
            {
                if (!CommunicationServiceHelpers.CanManageCommunication(_currentUser))
                {
                    throw new UnauthorizedAccessException("You are not authorized to change notice status.");
                }

                EnsureHodCanManageNotice(existing);
            }

            var updated = await _repository.UpdateNoticeStatusAsync(
                noticeId,
                newStatus,
                request.IsPinned,
                _currentUser?.UserId,
                cancellationToken).ConfigureAwait(false);

            await CommunicationServiceHelpers.TryAuditAsync(
                _auditService,
                _currentUser,
                "UPDATE_NOTICE_STATUS",
                "comm.Notices",
                noticeId,
                new { existing.Status, existing.IsPinned },
                new { Status = newStatus, IsPinned = request.IsPinned ?? existing.IsPinned },
                cancellationToken).ConfigureAwait(false);

            if (newStatus == NoticeStatuses.Published && (request.DispatchEmailOutbox || request.DispatchInAppNotification))
            {
                await DispatchNoticeNotificationsAsync(
                    existing,
                    request.DispatchEmailOutbox,
                    request.DispatchInAppNotification,
                    request.EmailRecipients,
                    cancellationToken).ConfigureAwait(false);
            }

            return updated;
        }

        private async Task DispatchNoticeNotificationsAsync(
            NoticeDto notice,
            bool dispatchEmail,
            bool dispatchInApp,
            IReadOnlyList<string>? explicitEmails,
            CancellationToken cancellationToken)
        {
            var recipients = await _repository.GetNoticeTargetRecipientsAsync(notice.NoticeId, cancellationToken).ConfigureAwait(false);
            var summary = string.IsNullOrWhiteSpace(notice.Summary)
                ? CommunicationServiceHelpers.SafeTruncate(notice.Body, 240) ?? notice.Title
                : notice.Summary;

            if (dispatchEmail && _notificationDispatcher != null)
            {
                var emails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (explicitEmails != null)
                {
                    foreach (var email in explicitEmails)
                    {
                        if (!string.IsNullOrWhiteSpace(email))
                        {
                            emails.Add(email.Trim());
                        }
                    }
                }

                foreach (var recipient in recipients)
                {
                    if (!string.IsNullOrWhiteSpace(recipient.Email))
                    {
                        emails.Add(recipient.Email.Trim());
                    }
                }

                var payloadJson = JsonSerializer.Serialize(new OutboxMessagePayload
                {
                    Body = $"{summary}\n\nCircular: {notice.NoticeNumber}\nCategory: {notice.Category}",
                    TemplateCode = "COM_GENERAL_NOTICE",
                    Category = InAppNotificationCategories.Notice,
                    LinkUrl = "/Communication?tab=notices"
                }, JsonOptions);

                foreach (var email in emails)
                {
                    await _notificationDispatcher.EnqueueAsync(
                        new NotificationDispatchRequest
                        {
                            JobType = "COM_GENERAL_NOTICE",
                            Channel = NotificationChannels.Email,
                            Recipient = email,
                            Subject = $"Notice: {notice.Title}",
                            PayloadJson = payloadJson,
                            CorrelationId = _currentUser?.CorrelationId
                        },
                        cancellationToken).ConfigureAwait(false);
                }
            }

            if (dispatchInApp && _inAppRepository != null)
            {
                var notifiedUsers = new HashSet<long>();
                foreach (var recipient in recipients)
                {
                    if (recipient.UserId > 0 && notifiedUsers.Add(recipient.UserId))
                    {
                        await _inAppRepository.CreateForUserAsync(
                            recipient.UserId,
                            $"Notice: {notice.Title}",
                            summary,
                            InAppNotificationCategories.Notice,
                            "/Communication?tab=notices",
                            null,
                            _currentUser?.CorrelationId,
                            cancellationToken).ConfigureAwait(false);
                    }
                }
            }
        }

        private void EnsureCanViewNotice(NoticeDto notice)
        {
            if (!CommunicationServiceHelpers.IsAuthenticated(_currentUser) || CommunicationServiceHelpers.IsAdminStaff(_currentUser))
            {
                return;
            }

            if (_currentUser!.IsInRole(SecurityConstants.HOD) && CanHodViewNotice(notice))
            {
                return;
            }

            if (!string.Equals(notice.Status, NoticeStatuses.Published, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Only published notices are visible to general users.");
            }

            if (notice.ExpiresAtUtc.HasValue && notice.ExpiresAtUtc.Value < DateTime.UtcNow)
            {
                throw new UnauthorizedAccessException("This notice has expired.");
            }

            if (notice.Targets.Count == 0)
            {
                return;
            }

            var callerRoles = _currentUser.RoleCodes;
            var callerDeptId = _currentUser.DepartmentId;

            var matched = notice.Targets.Any(t =>
                (string.IsNullOrWhiteSpace(t.TargetRoleCode)
                 || string.Equals(t.TargetRoleCode, "ALL", StringComparison.OrdinalIgnoreCase)
                 || callerRoles.Any(r => string.Equals(r, t.TargetRoleCode, StringComparison.OrdinalIgnoreCase)))
                && (!t.DepartmentId.HasValue || !callerDeptId.HasValue || t.DepartmentId.Value == callerDeptId.Value));

            if (!matched)
            {
                throw new UnauthorizedAccessException("You are not in the target audience for this notice.");
            }
        }

        private bool CanHodViewNotice(NoticeDto notice)
        {
            if (_currentUser!.UserId.HasValue && notice.CreatedByUserId == _currentUser.UserId.Value)
            {
                return true;
            }

            var isPublished = string.Equals(notice.Status, NoticeStatuses.Published, StringComparison.OrdinalIgnoreCase)
                && (!notice.ExpiresAtUtc.HasValue || notice.ExpiresAtUtc.Value >= DateTime.UtcNow);

            if (!isPublished)
            {
                return _currentUser.DepartmentId.HasValue
                    && notice.Targets.Count > 0
                    && notice.Targets.All(t => t.DepartmentId == _currentUser.DepartmentId.Value);
            }

            if (!_currentUser.DepartmentId.HasValue || notice.Targets.Count == 0)
            {
                return true;
            }

            var deptId = _currentUser.DepartmentId.Value;
            return notice.Targets.Any(t => !t.DepartmentId.HasValue || t.DepartmentId.Value == deptId);
        }

        private void EnsureHodCanManageNotice(NoticeDto notice)
        {
            if (CommunicationServiceHelpers.IsAdminStaff(_currentUser) || !_currentUser!.IsInRole(SecurityConstants.HOD))
            {
                return;
            }

            if (_currentUser.UserId.HasValue && notice.CreatedByUserId == _currentUser.UserId.Value)
            {
                return;
            }

            if (_currentUser.DepartmentId.HasValue
                && notice.Targets.Count > 0
                && notice.Targets.All(t => t.DepartmentId == _currentUser.DepartmentId.Value))
            {
                return;
            }

            throw new UnauthorizedAccessException("HOD can manage only notices created by them or scoped exclusively to their department.");
        }

        private void EnsureHodTargetScope(IReadOnlyList<NoticeTargetInput> targets)
        {
            if (CommunicationServiceHelpers.IsAdminStaff(_currentUser) || !_currentUser!.IsInRole(SecurityConstants.HOD))
            {
                return;
            }

            if (targets.Count == 0)
            {
                throw new UnauthorizedAccessException("HOD notices must specify at least one department-scoped target.");
            }

            if (_currentUser.DepartmentId.HasValue)
            {
                var deptId = _currentUser.DepartmentId.Value;
                if (targets.Any(t => !t.DepartmentId.HasValue || t.DepartmentId.Value != deptId))
                {
                    throw new UnauthorizedAccessException("HOD cannot publish campus-wide or cross-department notices.");
                }
            }
            else if (targets.Any(t => !t.DepartmentId.HasValue))
            {
                throw new UnauthorizedAccessException("HOD cannot publish campus-wide notices without a target department.");
            }
        }

        private static List<NoticeTargetInput> NormalizeTargets(List<NoticeTargetInput>? targets)
        {
            var results = new List<NoticeTargetInput>();
            if (targets == null || targets.Count == 0)
            {
                return results;
            }

            foreach (var item in targets)
            {
                if (item == null)
                {
                    continue;
                }

                var roleCode = string.IsNullOrWhiteSpace(item.TargetRoleCode)
                    ? null
                    : item.TargetRoleCode.Trim().ToUpperInvariant();
                if (roleCode != null && roleCode != "ALL" && !SecurityConstants.Roles.All.Contains(roleCode, StringComparer.OrdinalIgnoreCase))
                {
                    throw new ArgumentException($"Unsupported target role '{item.TargetRoleCode}'.", nameof(targets));
                }

                results.Add(new NoticeTargetInput
                {
                    TargetRoleCode = roleCode,
                    DepartmentId = item.DepartmentId is > 0 ? item.DepartmentId : null,
                    ProgramId = item.ProgramId is > 0 ? item.ProgramId : null,
                    BatchLabel = CommunicationServiceHelpers.SafeTruncate(item.BatchLabel, 64)
                });
            }

            return results;
        }
    }
}
