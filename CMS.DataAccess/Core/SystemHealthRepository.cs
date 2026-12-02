// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Repository executing auth.usp_AUTH_HealthCheck for database readiness probes without leaking SqlClient upstream.

namespace CMS.DataAccess.Core
{
    public sealed class DatabaseHealthStatus
    {
        public bool IsHealthy { get; set; }

        public string DatabaseName { get; set; } = string.Empty;

        public DateTime ServerTimeUtc { get; set; }

        public string SqlProductVersion { get; set; } = string.Empty;
    }

    public interface ISystemHealthRepository
    {
        Task<DatabaseHealthStatus?> CheckHealthAsync(CancellationToken cancellationToken = default);
    }

    public sealed class SqlSystemHealthRepository : ISystemHealthRepository
    {
        public const string HealthCheckStoredProcedure = "auth.usp_AUTH_HealthCheck";

        private readonly ISqlHelper _sqlHelper;

        public SqlSystemHealthRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<DatabaseHealthStatus?> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteSingleAsync(
                HealthCheckStoredProcedure,
                static reader => new DatabaseHealthStatus
                {
                    IsHealthy = !reader.IsDBNull(0) && Convert.ToBoolean(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture),
                    DatabaseName = reader.IsDBNull(1) ? string.Empty : Convert.ToString(reader.GetValue(1), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
                    ServerTimeUtc = reader.IsDBNull(2) ? DateTime.UtcNow : Convert.ToDateTime(reader.GetValue(2), System.Globalization.CultureInfo.InvariantCulture),
                    SqlProductVersion = reader.IsDBNull(3) ? string.Empty : Convert.ToString(reader.GetValue(3), System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty
                },
                cancellationToken: cancellationToken);
        }
    }
}
