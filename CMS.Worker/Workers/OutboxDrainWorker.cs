// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Outbox background worker draining comm.usp_COM_OutboxJob_ClaimBatch on configurable intervals.

using CMS.DataAccess.Communication;
using CMS.DataAccess.Core;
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

        public OutboxDrainWorker(
            IOutboxRepository outboxRepository,
            IOptionsMonitor<OutboxOptions> outboxOptions,
            IOptions<DatabaseOptions> databaseOptions,
            ILogger<OutboxDrainWorker> logger)
        {
            ArgumentNullException.ThrowIfNull(outboxRepository);
            ArgumentNullException.ThrowIfNull(outboxOptions);
            ArgumentNullException.ThrowIfNull(databaseOptions);
            ArgumentNullException.ThrowIfNull(logger);

            _outboxRepository = outboxRepository;
            _outboxOptions = outboxOptions;
            _databaseOptions = databaseOptions;
            _logger = logger;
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
                    // Phase 0 foundation completes claimed test jobs; Sprint 1 plugs SMTP/SMS channel dispatchers here.
                    _logger.LogInformation(
                        "Claimed outbox job {OutboxJobId} ({JobType}/{Channel}) for {Recipient}.",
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
                    await _outboxRepository
                        .MarkFailedAsync(job.OutboxJobId, ex.Message, 60, workerId, cancellationToken)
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
