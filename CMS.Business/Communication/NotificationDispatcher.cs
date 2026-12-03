// Author: Anushka
// Date: 2026-12-02
// Purpose: Implements INotificationDispatcher and template-based notification queueing into comm.OutboxJobs (FR-COM-02).

using System.Text.Json;
using System.Text.RegularExpressions;
using CMS.Business.Common;
using CMS.DataAccess.Communication;
using CMS.Models.Communication;

namespace CMS.Business.Communication
{
    public interface ITemplatedNotificationService
    {
        Task<long> EnqueueFromTemplateAsync(
            EnqueueTemplatedNotificationRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<NotificationTemplateDto>> ListTemplatesAsync(
            string? channel = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default);

        Task<long> UpsertTemplateAsync(
            UpsertNotificationTemplateRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<OutboxJobSummaryDto>> ListOutboxJobsAsync(
            string? status = null,
            string? channel = null,
            string? jobType = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default);

        Task<int> RetryDeadLetterJobAsync(
            long outboxJobId,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SmsSandboxMessageDto>> ListSmsSandboxAsync(
            string? recipientMobile = null,
            string? jobType = null,
            int maxRows = 50,
            CancellationToken cancellationToken = default);
    }

    public sealed partial class NotificationDispatcher : INotificationDispatcher, ITemplatedNotificationService
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly ICommunicationRepository _repository;

        public NotificationDispatcher(ICommunicationRepository repository)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
        }

        public async Task<long> EnqueueAsync(
            NotificationDispatchRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.JobType))
            {
                throw new ArgumentException("JobType is required.", nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.Recipient))
            {
                throw new ArgumentException("Recipient is required.", nameof(request));
            }

            var channel = string.IsNullOrWhiteSpace(request.Channel)
                ? NotificationChannels.Email
                : request.Channel.Trim().ToUpperInvariant();

            if (!NotificationChannels.All.Contains(channel, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Unsupported notification channel '{request.Channel}'.", nameof(request));
            }

            var payload = string.IsNullOrWhiteSpace(request.PayloadJson) ? "{}" : request.PayloadJson;

            return await _repository.EnqueueOutboxJobAsync(
                new OutboxEnqueueDto
                {
                    JobType = request.JobType.Trim(),
                    Channel = channel,
                    Recipient = request.Recipient.Trim(),
                    Subject = string.IsNullOrWhiteSpace(request.Subject) ? null : request.Subject.Trim(),
                    PayloadJson = payload,
                    MaxAttempts = 5,
                    NextAttemptUtc = request.ScheduledAtUtc,
                    CorrelationId = request.CorrelationId
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<long> EnqueueFromTemplateAsync(
            EnqueueTemplatedNotificationRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.TemplateCode))
            {
                throw new ArgumentException("TemplateCode is required.", nameof(request));
            }

            if (string.IsNullOrWhiteSpace(request.Recipient))
            {
                throw new ArgumentException("Recipient is required.", nameof(request));
            }

            var templateCode = request.TemplateCode.Trim().ToUpperInvariant();
            var template = await _repository.GetTemplateByCodeAsync(templateCode, cancellationToken).ConfigureAwait(false);
            if (template == null)
            {
                throw new KeyNotFoundException($"Active notification template '{templateCode}' was not found.");
            }

            var renderedSubject = template.SubjectTemplate == null
                ? null
                : RenderTokens(template.SubjectTemplate, request.Tokens);
            var renderedBody = RenderTokens(template.BodyTemplate, request.Tokens);

            var payloadJson = JsonSerializer.Serialize(new OutboxMessagePayload
            {
                Body = renderedBody,
                TemplateCode = template.TemplateCode,
                DltTemplateId = template.DltTemplateId
            }, JsonOptions);

            return await EnqueueAsync(
                new NotificationDispatchRequest
                {
                    JobType = template.TemplateCode,
                    Channel = template.Channel,
                    Recipient = request.Recipient.Trim(),
                    Subject = renderedSubject,
                    PayloadJson = payloadJson,
                    CorrelationId = request.CorrelationId,
                    ScheduledAtUtc = request.ScheduledAtUtc
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<NotificationTemplateDto>> ListTemplatesAsync(
            string? channel = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListTemplatesAsync(channel, activeOnly, cancellationToken);
        }

        public Task<long> UpsertTemplateAsync(
            UpsertNotificationTemplateRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.TemplateCode) || string.IsNullOrWhiteSpace(request.TemplateName) || string.IsNullOrWhiteSpace(request.BodyTemplate))
            {
                throw new ArgumentException("TemplateCode, TemplateName, and BodyTemplate are required.", nameof(request));
            }

            var channel = request.Channel.Trim().ToUpperInvariant();
            if (!NotificationChannels.All.Contains(channel, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Unsupported channel '{request.Channel}'.", nameof(request));
            }

            request.TemplateCode = request.TemplateCode.Trim().ToUpperInvariant();
            request.TemplateName = request.TemplateName.Trim();
            request.Channel = channel;

            return _repository.UpsertTemplateAsync(request, cancellationToken);
        }

        public Task<IReadOnlyList<OutboxJobSummaryDto>> ListOutboxJobsAsync(
            string? status = null,
            string? channel = null,
            string? jobType = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListOutboxJobsAsync(status, channel, jobType, maxRows, cancellationToken);
        }

        public Task<int> RetryDeadLetterJobAsync(long outboxJobId, CancellationToken cancellationToken = default)
        {
            if (outboxJobId <= 0)
            {
                throw new ArgumentException("Valid OutboxJobId is required.", nameof(outboxJobId));
            }

            return _repository.RetryDeadLetterJobAsync(outboxJobId, cancellationToken);
        }

        public Task<IReadOnlyList<SmsSandboxMessageDto>> ListSmsSandboxAsync(
            string? recipientMobile = null,
            string? jobType = null,
            int maxRows = 50,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListSmsSandboxAsync(recipientMobile, jobType, maxRows, cancellationToken);
        }

        public static string RenderTokens(string templateText, IReadOnlyDictionary<string, string>? tokens)
        {
            if (string.IsNullOrEmpty(templateText) || tokens == null || tokens.Count == 0)
            {
                return templateText;
            }

            return TokenPattern().Replace(templateText, match =>
            {
                var key = match.Groups[1].Value;
                return tokens.TryGetValue(key, out var replacement) ? replacement : match.Value;
            });
        }

        [GeneratedRegex(@"\{\{([A-Za-z0-9_]+)\}\}", RegexOptions.CultureInvariant)]
        private static partial Regex TokenPattern();
    }

    public sealed class OutboxMessagePayload
    {
        public string Body { get; set; } = string.Empty;
        public string? TemplateCode { get; set; }
        public string? DltTemplateId { get; set; }
        public string? Category { get; set; }
        public string? LinkUrl { get; set; }
    }
}
