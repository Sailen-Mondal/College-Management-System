// Author: Anushka
// Date: 2026-12-02
// Purpose: Low-frequency embedded outbox drain hosted service for free-tier UAT when Outbox:RunEmbeddedInApi is true.

using CMS.Business.Communication;

namespace CMS.Api.Controllers.Communication
{
    public sealed class EmbeddedOutboxHostedService : BackgroundService
    {
        private readonly IOutboxDrainCoordinator _drainCoordinator;
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmbeddedOutboxHostedService> _logger;

        public EmbeddedOutboxHostedService(
            IOutboxDrainCoordinator drainCoordinator,
            IConfiguration configuration,
            ILogger<EmbeddedOutboxHostedService> logger)
        {
            ArgumentNullException.ThrowIfNull(drainCoordinator);
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(logger);

            _drainCoordinator = drainCoordinator;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalSeconds = _configuration.GetValue<int?>("Outbox:PollingIntervalSeconds") ?? 120;
            if (intervalSeconds < 30)
            {
                intervalSeconds = 30;
            }

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));

            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                if (!_configuration.GetValue<bool>("Outbox:RunEmbeddedInApi"))
                {
                    continue;
                }

                try
                {
                    var result = await _drainCoordinator
                        .DrainBatchAsync(20, $"cms-api-embedded-{Environment.MachineName}", 120, stoppingToken)
                        .ConfigureAwait(false);
                    if (result.ClaimedCount > 0)
                    {
                        _logger.LogInformation(
                            "Embedded API outbox drain processed {Claimed} jobs ({Succeeded} succeeded, {Failed} failed).",
                            result.ClaimedCount,
                            result.SucceededCount,
                            result.FailedCount);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unhandled error in EmbeddedOutboxHostedService.");
                }
            }
        }
    }
}
