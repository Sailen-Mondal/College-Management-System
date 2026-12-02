// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Unit tests verifying SqlAppLogWriter TVP parameter schema and isolated LogWriterConnection routing.

using CMS.DataAccess.Core;
using CMS.DataAccess.Logging;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlClient.Server;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.DataAccess
{
    public sealed class SqlAppLogWriterTests
    {
        [Fact]
        public async Task WriteBatchAsync_UsesLogWriterConnectionAndStructuredAppLogTvp()
        {
            string? capturedConn = null;
            string? capturedProc = null;
            IReadOnlyList<SqlParameter>? capturedParams = null;

            var sqlHelperMock = new Mock<ISqlHelper>();
            sqlHelperMock
                .Setup(h => h.ExecuteNonQueryAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<IReadOnlyList<SqlParameter>?>(),
                    It.IsAny<CancellationToken>()))
                .Callback<string, string, IReadOnlyList<SqlParameter>?, CancellationToken>((conn, proc, prms, _) =>
                {
                    capturedConn = conn;
                    capturedProc = proc;
                    capturedParams = prms;
                })
                .ReturnsAsync(1);

            var options = Options.Create(new DatabaseOptions
            {
                DefaultConnection = "Server=localhost;Database=CMS_Dev;User Id=cms_app;",
                LogWriterConnection = "Server=localhost;Database=CMS_Dev;User Id=cms_log_writer;"
            });

            var writer = new SqlAppLogWriter(sqlHelperMock.Object, options);

            var written = await writer.WriteBatchAsync(new[]
            {
                new AppLogRecord
                {
                    Message = "Ping logged",
                    MessageTemplate = "Ping logged",
                    Level = "Information",
                    TimeStamp = DateTime.UtcNow,
                    CorrelationId = "corr-log-01",
                    UserId = 101,
                    SourceContext = "CMS.Api",
                    RequestPath = "/api/v1/system/ping"
                }
            });

            Assert.Equal(1, written);
            Assert.Equal(options.Value.LogWriterConnection, capturedConn);
            Assert.Equal(SqlAppLogWriter.BulkInsertStoredProcedure, capturedProc);
            Assert.NotNull(capturedParams);
            var tvp = Assert.Single(capturedParams);
            Assert.Equal("@Logs", tvp.ParameterName);
            Assert.Equal(SqlAppLogWriter.TvpTypeName, tvp.TypeName);

            var records = Assert.IsAssignableFrom<IReadOnlyList<SqlDataRecord>>(tvp.Value);
            var row = Assert.Single(records);
            Assert.Equal(10, row.FieldCount);
            Assert.Equal("Ping logged", row.GetString(0));
            Assert.Equal("corr-log-01", row.GetString(6));
            Assert.Equal(101L, row.GetInt64(7));
        }

        [Fact]
        public async Task WriteBatchAsync_EmptyCollectionSkipsDatabaseCall()
        {
            var sqlHelperMock = new Mock<ISqlHelper>(MockBehavior.Strict);
            var writer = new SqlAppLogWriter(sqlHelperMock.Object, Options.Create(new DatabaseOptions()));

            var written = await writer.WriteBatchAsync(Array.Empty<AppLogRecord>());

            Assert.Equal(0, written);
            sqlHelperMock.VerifyNoOtherCalls();
        }
    }
}
