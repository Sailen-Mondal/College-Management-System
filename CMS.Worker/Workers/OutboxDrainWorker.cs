// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Outbox background worker draining comm.usp_COM_OutboxJob_ClaimBatch and dispatching through Email/SMS channels.

using CMS.Business.Communication;
using CMS.DataAccess.Communication;
using CMS.DataAccess.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CMS.Worker.Workers
{
    public sealed class OutboxOptions
    {
        public const string SectionName = "Outbox";

        public bool RunEmbeddedInApi { get; set; }

        public int PollingIntervalSeconds { get; set; } = 30;

        public int BatchSize { get; set; } = 20;

        public int LockDurationSeconds { get; set; } = 120;

        public string WorkerId { get; set; } = "cms-worker-default";
    }

    public sealed class OutboxDrainWorker : BackgroundService
    {
        private readonly IOutboxRepository _outboxRepository;
        private readonly IOptionsMonitor<OutboxOptions> _outboxOptions;
        private readonly IOptions<DatabaseOptions> _databaseOptions;
        private readonly ILogger<OutboxDrainWorker> _logger;
        private readonly IOutboxJobProcessor? _jobProcessor;

        public OutboxDrainWorker(
            IOutboxRepository outboxRepository,
            IOptionsMonitor<OutboxOptions> outboxOptions,
            IOptions<DatabaseOptions> databaseOptions,
            ILogger<OutboxDrainWorker> logger)
            : this(outboxRepository, outboxOptions, databaseOptions, logger, null)
        {
        }

        [ActivatorUtilitiesConstructor]
        public OutboxDrainWorker(
            IOutboxRepository outboxRepository,
            IOptionsMonitor<OutboxOptions> outboxOptions,
            IOptions<DatabaseOptions> databaseOptions,
            ILogger<OutboxDrainWorker> logger,
            IOutboxJobProcessor? jobProcessor)
        {
            ArgumentNullException.ThrowIfNull(outboxRepository);
            ArgumentNullException.ThrowIfNull(outboxOptions);
            ArgumentNullException.ThrowIfNull(databaseOptions);
            ArgumentNullException.ThrowIfNull(logger);

            _outboxRepository = outboxRepository;
            _outboxOptions = outboxOptions;
            _databaseOptions = databaseOptions;
            _logger = logger;
            _jobProcessor = jobProcessor;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var initialOptions = _outboxOptions.CurrentValue;
            if (initialOptions.RunEmbeddedInApi)
            {
                _logger.LogInformation("Outbox:RunEmbeddedInApi is enabled; standalone CMS.Worker polling is paused.");
                try
                {
                    await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // Normal shutdown when embedded mode keeps standalone worker idle.
                }

                return;
            }

            var intervalSeconds = initialOptions.PollingIntervalSeconds > 0 ? initialOptions.PollingIntervalSeconds : 30;
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));

            await DrainOnceSafeAsync(stoppingToken).ConfigureAwait(false);

            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                await DrainOnceSafeAsync(stoppingToken).ConfigureAwait(false);
            }
        }

        public async Task<int> DrainOnceAsync(CancellationToken cancellationToken)
        {
            var options = _outboxOptions.CurrentValue;
            if (options.RunEmbeddedInApi)
            {
                return 0;
            }

            if (string.IsNullOrWhiteSpace(_databaseOptions.Value.DefaultConnection))
            {
                _logger.LogWarning("Skipping outbox poll because Database:DefaultConnection is empty.");
                return 0;
            }

            var workerId = string.IsNullOrWhiteSpace(options.WorkerId) ? Environment.MachineName : options.WorkerId;
            var batch = await _outboxRepository
                .ClaimBatchAsync(options.BatchSize, workerId, options.LockDurationSeconds, cancellationToken)
                .ConfigureAwait(false);

            foreach (var job in batch)
            {
                try
                {
                    if (_jobProcessor != null)
                    {
                        await _jobProcessor.ProcessJobAsync(job, cancellationToken).ConfigureAwait(false);
                    }

                    _logger.LogInformation(
                        "Dispatched outbox job {OutboxJobId} ({JobType}/{Channel}) for {Recipient}.",
                        job.OutboxJobId,
                        job.JobType,
                        job.Channel,
                        job.Recipient);

                    await _outboxRepository
                        .MarkCompleteAsync(job.OutboxJobId, workerId, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Failed processing outbox job {OutboxJobId}.", job.OutboxJobId);
                    var retryDelaySeconds = Math.Min(3600, 60 * Math.Max(1, job.AttemptCount));
                    await _outboxRepository
                        .MarkFailedAsync(job.OutboxJobId, ex.Message, retryDelaySeconds, workerId, cancellationToken)
                        .ConfigureAwait(false);
                }
            }

            return batch.Count;
        }

        private async Task DrainOnceSafeAsync(CancellationToken cancellationToken)
        {
            try
            {
                await DrainOnceAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Graceful cancellation on host shutdown.
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error while polling outbox jobs.");
            }
        }
    }
}
