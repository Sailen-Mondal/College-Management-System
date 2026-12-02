// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Readiness health check verifying database connectivity through auth.usp_AUTH_HealthCheck.

using CMS.DataAccess.Core;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CMS.Api.Health
{
    public sealed class DatabaseReadinessHealthCheck : IHealthCheck
    {
        private readonly ISystemHealthRepository _healthRepository;

        public DatabaseReadinessHealthCheck(ISystemHealthRepository healthRepository)
        {
            ArgumentNullException.ThrowIfNull(healthRepository);
            _healthRepository = healthRepository;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var status = await _healthRepository.CheckHealthAsync(cancellationToken).ConfigureAwait(false);
                if (status is { IsHealthy: true })
                {
                    var data = new Dictionary<string, object>
                    {
                        ["database"] = status.DatabaseName,
                        ["serverTimeUtc"] = status.ServerTimeUtc
                    };

                    return HealthCheckResult.Healthy("Database readiness check succeeded.", data);
                }

                return HealthCheckResult.Unhealthy("Database health stored procedure did not report healthy status.");
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("Database readiness check failed.", ex);
            }
        }
    }
}
