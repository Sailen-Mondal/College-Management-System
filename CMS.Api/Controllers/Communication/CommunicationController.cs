// Author: Anushka
// Date: 2026-12-02
// Purpose: REST API controller for Communication Outbox, templates, on-demand drain, and In-App SMS Sandbox (FR-COM-02).

using System.Text.Json;
using CMS.Business.Common;
using CMS.Business.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Communication
{
    [ApiController]
    [Authorize(Policy = "RequireAdminStaff")]
    [Route("api/v1/communication")]
    public sealed class CommunicationController : ControllerBase
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        private readonly INotificationDispatcher _dispatcher;
        private readonly ITemplatedNotificationService _notificationService;
        private readonly IOutboxDrainCoordinator _drainCoordinator;
        private readonly IServiceProvider _serviceProvider;

        public CommunicationController(
            INotificationDispatcher dispatcher,
            ITemplatedNotificationService notificationService,
            IOutboxDrainCoordinator drainCoordinator,
            IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(dispatcher);
            ArgumentNullException.ThrowIfNull(notificationService);
            ArgumentNullException.ThrowIfNull(drainCoordinator);
            ArgumentNullException.ThrowIfNull(serviceProvider);

            _dispatcher = dispatcher;
            _notificationService = notificationService;
            _drainCoordinator = drainCoordinator;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("templates")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<NotificationTemplateDto>>>> ListTemplates(
            [FromQuery] string? channel,
            [FromQuery] bool? activeOnly,
            CancellationToken cancellationToken)
        {
            var items = await _notificationService.ListTemplatesAsync(channel, activeOnly, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<NotificationTemplateDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("templates")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertTemplate(
            [FromBody] UpsertNotificationTemplateRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var id = await _notificationService.UpsertTemplateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(id, GetCorrelationId()));
        }

        [HttpGet("outbox")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<OutboxJobSummaryDto>>>> ListOutboxJobs(
            [FromQuery] string? status,
            [FromQuery] string? channel,
            [FromQuery] string? jobType,
            [FromQuery] int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var items = await _notificationService
                .ListOutboxJobsAsync(status, channel, jobType, maxRows, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<OutboxJobSummaryDto>>.Ok(items, GetCorrelationId()));
        }

        [HttpPost("outbox/enqueue-templated")]
        public async Task<ActionResult<ApiEnvelope<long>>> EnqueueTemplated(
            [FromBody] EnqueueTemplatedNotificationRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(request.CorrelationId))
            {
                request.CorrelationId = GetCorrelationId();
            }

            var jobId = await _notificationService.EnqueueFromTemplateAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<long>.Ok(jobId, GetCorrelationId()));
        }

        [HttpPost("outbox/enqueue")]
        public async Task<ActionResult<ApiEnvelope<long>>> EnqueueRaw(
            [FromBody] EnqueueRawNotificationRequest request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            var payloadJson = JsonSerializer.Serialize(new OutboxMessagePayload
            {
                Body = request.Body,
                DltTemplateId = request.DltTemplateId
            }, JsonOptions);

            var jobId = await _dispatcher.EnqueueAsync(
                new NotificationDispatchRequest
                {
                    JobType = request.JobType.Trim(),
                    Channel = request.Channel.Trim().ToUpperInvariant(),
                    Recipient = request.Recipient.Trim(),
                    Subject = request.Subject,
                    PayloadJson = payloadJson,
                    CorrelationId = string.IsNullOrWhiteSpace(request.CorrelationId) ? GetCorrelationId() : request.CorrelationId,
                    ScheduledAtUtc = request.ScheduledAtUtc
                },
                cancellationToken).ConfigureAwait(false);

            return Ok(ApiEnvelope<long>.Ok(jobId, GetCorrelationId()));
        }

        [HttpPost("outbox/{outboxJobId:long}/retry")]
        public async Task<ActionResult<ApiEnvelope<int>>> RetryDeadLetter(
            long outboxJobId,
            CancellationToken cancellationToken)
        {
            var updated = await _notificationService.RetryDeadLetterJobAsync(outboxJobId, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<int>.Ok(updated, GetCorrelationId()));
        }

        [HttpPost("outbox/drain")]
        public async Task<ActionResult<ApiEnvelope<OutboxDrainResultDto>>> DrainOutbox(
            [FromQuery] int batchSize = 20,
            CancellationToken cancellationToken = default)
        {
            var result = await _drainCoordinator
                .DrainBatchAsync(batchSize, $"cms-api-ondemand-{Environment.MachineName}", 120, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<OutboxDrainResultDto>.Ok(result, GetCorrelationId()));
        }

        [HttpGet("sms-sandbox")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<SmsSandboxMessageDto>>>> ListSmsSandbox(
            [FromQuery] string? recipientMobile,
            [FromQuery] string? jobType,
            [FromQuery] int maxRows = 50,
            CancellationToken cancellationToken = default)
        {
            var items = await _notificationService
                .ListSmsSandboxAsync(recipientMobile, jobType, maxRows, cancellationToken)
                .ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<SmsSandboxMessageDto>>.Ok(items, GetCorrelationId()));
        }

        private async Task ValidateAsync<T>(T model, CancellationToken cancellationToken)
        {
            var validator = _serviceProvider.GetService<IValidator<T>>();
            if (validator != null)
            {
                await validator.ValidateAndThrowAsync(model, cancellationToken).ConfigureAwait(false);
            }
        }

        private string GetCorrelationId()
        {
            return HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString() ?? HttpContext.TraceIdentifier
                : HttpContext.TraceIdentifier;
        }
    }
}
