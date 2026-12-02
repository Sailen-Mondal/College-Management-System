// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: TVP writer calling logging.usp_LOG_AppLogs_BulkInsert using isolated cms_log_writer credentials (CR #3).

using System.Data;
using CMS.DataAccess.Core;
using Microsoft.Data.SqlClient.Server;
using Microsoft.Extensions.Options;

namespace CMS.DataAccess.Logging
{
    public sealed class AppLogRecord
    {
        public string Message { get; set; } = string.Empty;

        public string? MessageTemplate { get; set; }

        public string Level { get; set; } = "Information";

        public DateTime TimeStamp { get; set; } = DateTime.UtcNow;

        public string? Exception { get; set; }

        public string? Properties { get; set; }

        public string? CorrelationId { get; set; }

        public long? UserId { get; set; }

        public string? SourceContext { get; set; }

        public string? RequestPath { get; set; }
    }

    public interface ISqlAppLogWriter
    {
        Task<int> WriteBatchAsync(IEnumerable<AppLogRecord> logs, CancellationToken cancellationToken = default);
    }

    public sealed class SqlAppLogWriter : ISqlAppLogWriter
    {
        public const string BulkInsertStoredProcedure = "logging.usp_LOG_AppLogs_BulkInsert";
        public const string TvpTypeName = "logging.AppLogTableType";

        // Column order and SQL types mirror [logging].[AppLogTableType] in CMS.Database.
        private static readonly SqlMetaData[] AppLogSchema =
        {
            new SqlMetaData("Message", SqlDbType.NVarChar, SqlMetaData.Max),
            new SqlMetaData("MessageTemplate", SqlDbType.NVarChar, SqlMetaData.Max),
            new SqlMetaData("Level", SqlDbType.NVarChar, 128),
            new SqlMetaData("TimeStamp", SqlDbType.DateTime2, 0, 3),
            new SqlMetaData("Exception", SqlDbType.NVarChar, SqlMetaData.Max),
            new SqlMetaData("Properties", SqlDbType.NVarChar, SqlMetaData.Max),
            new SqlMetaData("CorrelationId", SqlDbType.NVarChar, 64),
            new SqlMetaData("UserId", SqlDbType.BigInt),
            new SqlMetaData("SourceContext", SqlDbType.NVarChar, 256),
            new SqlMetaData("RequestPath", SqlDbType.NVarChar, 512)
        };

        private readonly ISqlHelper _sqlHelper;
        private readonly DatabaseOptions _options;

        public SqlAppLogWriter(ISqlHelper sqlHelper, IOptions<DatabaseOptions> options)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            ArgumentNullException.ThrowIfNull(options);

            _sqlHelper = sqlHelper;
            _options = options.Value;
        }

        public async Task<int> WriteBatchAsync(IEnumerable<AppLogRecord> logs, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(logs);

            var batch = logs as ICollection<AppLogRecord> ?? logs.ToList();
            if (batch.Count == 0)
            {
                return 0;
            }

            var tvpParam = TvpBuilder.BuildParameter(
                "@Logs",
                TvpTypeName,
                AppLogSchema,
                batch,
                static (record, entry) =>
                {
                    record.SetString(0, entry.Message ?? string.Empty);
                    TvpBuilder.SetNullableString(record, 1, entry.MessageTemplate);
                    record.SetString(2, string.IsNullOrWhiteSpace(entry.Level) ? "Information" : entry.Level);
                    record.SetDateTime(3, entry.TimeStamp);
                    TvpBuilder.SetNullableString(record, 4, entry.Exception);
                    TvpBuilder.SetNullableString(record, 5, entry.Properties);
                    TvpBuilder.SetNullableString(record, 6, entry.CorrelationId);
                    TvpBuilder.SetNullableInt64(record, 7, entry.UserId);
                    TvpBuilder.SetNullableString(record, 8, entry.SourceContext);
                    TvpBuilder.SetNullableString(record, 9, entry.RequestPath);
                });

            var connectionString = !string.IsNullOrWhiteSpace(_options.LogWriterConnection)
                ? _options.LogWriterConnection
                : _options.DefaultConnection;

            return await _sqlHelper
                .ExecuteNonQueryAsync(connectionString, BulkInsertStoredProcedure, new[] { tvpParam }, cancellationToken)
                .ConfigureAwait(false);
        }
    }
}
