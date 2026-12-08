// Author: Anushka
// Date: 2026-12-02
// Purpose: Processes claimed outbox jobs across EMAIL/SMS/INAPP channels and coordinates batch draining.

using System.Text.Json;
using CMS.DataAccess.Communication;
using CMS.Models.Communication;
using Microsoft.Extensions.DependencyInjection;

namespace CMS.Business.Communication
{
    public interface IOutboxJobProcessor
    {
        Task ProcessJobAsync(OutboxJobDto job, CancellationToken cancellationToken = default);
    }

    public interface IOutboxDrainCoordinator
    {
        Task<OutboxDrainResultDto> DrainBatchAsync(
            int batchSize,
            string workerId,
            int lockDurationSeconds,
            CancellationToken cancellationToken = default);
    }

    public sealed class OutboxJobProcessor : IOutboxJobProcessor
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly IEmailChannelSender _emailSender;
        private readonly ISmsChannelSender _smsSender;
        private readonly IInAppChannelSender? _inAppSender;

        public OutboxJobProcessor(IEmailChannelSender emailSender, ISmsChannelSender smsSender)
            : this(emailSender, smsSender, null)
        {
        }

        [ActivatorUtilitiesConstructor]
        public OutboxJobProcessor(
            IEmailChannelSender emailSender,
            ISmsChannelSender smsSender,
            IInAppChannelSender? inAppSender)
        {
            ArgumentNullException.ThrowIfNull(emailSender);
            ArgumentNullException.ThrowIfNull(smsSender);
            _emailSender = emailSender;
            _smsSender = smsSender;
            _inAppSender = inAppSender;
        }

        public async Task ProcessJobAsync(OutboxJobDto job, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(job);

            var payload = ParsePayload(job.PayloadJson);
            var body = !string.IsNullOrWhiteSpace(payload.Body)
                ? payload.Body
                : FormatFallbackBody(job.Subject, job.JobType, job.PayloadJson);
            var channel = (job.Channel ?? NotificationChannels.Email).Trim().ToUpperInvariant();

            switch (channel)
            {
                case NotificationChannels.Email:
                    await _emailSender.SendAsync(
                        job.Recipient,
                        job.Subject ?? $"Notification: {job.JobType}",
                        body,
                        cancellationToken).ConfigureAwait(false);
                    break;

                case NotificationChannels.Sms:
                    await _smsSender.SendAsync(
                        job.OutboxJobId,
                        job.Recipient,
                        body,
                        job.JobType,
                        payload.DltTemplateId,
                        job.CorrelationId,
                        cancellationToken).ConfigureAwait(false);
                    break;

                case NotificationChannels.InApp:
                    if (_inAppSender != null)
                    {
                        var category = !string.IsNullOrWhiteSpace(payload.Category)
                            ? payload.Category
                            : InferInAppCategory(job.JobType);
                        await _inAppSender.SendAsync(
                            job.OutboxJobId,
                            job.Recipient,
                            job.Subject ?? $"Notification: {job.JobType}",
                            body,
                            category,
                            payload.LinkUrl,
                            job.CorrelationId,
                            cancellationToken).ConfigureAwait(false);
                    }
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported outbox channel '{job.Channel}'.");
            }
        }

        private static string InferInAppCategory(string? jobType)
        {
            if (string.IsNullOrWhiteSpace(jobType))
            {
                return InAppNotificationCategories.System;
            }

            var upper = jobType.Trim().ToUpperInvariant();
            if (upper.Contains("NOTICE", StringComparison.Ordinal))
            {
                return InAppNotificationCategories.Notice;
            }
            if (upper.Contains("HELPDESK", StringComparison.Ordinal) || upper.Contains("TICKET", StringComparison.Ordinal))
            {
                return InAppNotificationCategories.Helpdesk;
            }
            if (upper.Contains("EVENT", StringComparison.Ordinal))
            {
                return InAppNotificationCategories.Event;
            }
            if (upper.Contains("ATT_", StringComparison.Ordinal))
            {
                return InAppNotificationCategories.Attendance;
            }
            if (upper.Contains("FEE_", StringComparison.Ordinal))
            {
                return InAppNotificationCategories.Fee;
            }
            if (upper.Contains("EXAM_", StringComparison.Ordinal))
            {
                return InAppNotificationCategories.Exam;
            }

            return InAppNotificationCategories.System;
        }

        private static OutboxMessagePayload ParsePayload(string payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson))
            {
                return new OutboxMessagePayload();
            }

            try
            {
                return JsonSerializer.Deserialize<OutboxMessagePayload>(payloadJson, JsonOptions)
                    ?? new OutboxMessagePayload { Body = payloadJson };
            }
            catch (JsonException)
            {
                return new OutboxMessagePayload { Body = payloadJson };
            }
        }

        private static string FormatFallbackBody(string? subject, string? jobType, string? payloadJson)
        {
            if (string.IsNullOrWhiteSpace(payloadJson))
            {
                return subject ?? $"CMS Notification ({jobType})";
            }

            try
            {
                using var doc = JsonDocument.Parse(payloadJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    var parts = new List<string>();
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (prop.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                        {
                            continue;
                        }
                        parts.Add($"{prop.Name}: {prop.Value}");
                    }

                    if (parts.Count > 0)
                    {
                        return $"{subject ?? jobType ?? "Notification"} - {string.Join(", ", parts)}";
                    }
                }
            }
            catch (JsonException)
            {
                // Return raw text if not JSON.
            }

            return payloadJson;
        }
    }

    public sealed class OutboxDrainCoordinator : IOutboxDrainCoordinator
    {
        private readonly IOutboxRepository _outboxRepository;
        private readonly IOutboxJobProcessor _jobProcessor;

        public OutboxDrainCoordinator(IOutboxRepository outboxRepository, IOutboxJobProcessor jobProcessor)
        {
            ArgumentNullException.ThrowIfNull(outboxRepository);
            ArgumentNullException.ThrowIfNull(jobProcessor);
            _outboxRepository = outboxRepository;
            _jobProcessor = jobProcessor;
        }

        public async Task<OutboxDrainResultDto> DrainBatchAsync(
            int batchSize,
            string workerId,
            int lockDurationSeconds,
            CancellationToken cancellationToken = default)
        {
            var effectiveWorkerId = string.IsNullOrWhiteSpace(workerId) ? "cms-outbox-worker" : workerId;
            var batch = await _outboxRepository
                .ClaimBatchAsync(batchSize, effectiveWorkerId, lockDurationSeconds, cancellationToken)
                .ConfigureAwait(false);

            var result = new OutboxDrainResultDto
            {
                ClaimedCount = batch.Count,
                WorkerId = effectiveWorkerId
            };

            foreach (var job in batch)
            {
                try
                {
                    await _jobProcessor.ProcessJobAsync(job, cancellationToken).ConfigureAwait(false);
                    await _outboxRepository
                        .MarkCompleteAsync(job.OutboxJobId, effectiveWorkerId, cancellationToken)
                        .ConfigureAwait(false);
                    result.SucceededCount++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    var retryDelaySeconds = Math.Min(3600, 60 * Math.Max(1, job.AttemptCount));
                    await _outboxRepository
                        .MarkFailedAsync(job.OutboxJobId, ex.Message, retryDelaySeconds, effectiveWorkerId, cancellationToken)
                        .ConfigureAwait(false);
                    result.FailedCount++;
                }
            }

            return result;
        }
    }
}
