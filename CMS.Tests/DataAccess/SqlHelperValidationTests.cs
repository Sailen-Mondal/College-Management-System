// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Unit tests enforcing SqlHelper stored-procedure-only naming validation.

using CMS.DataAccess.Core;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.DataAccess
{
    public sealed class SqlHelperValidationTests
    {
        [Theory]
        [InlineData("auth.usp_AUTH_HealthCheck")]
        [InlineData("comm.usp_COM_OutboxJob_ClaimBatch")]
        [InlineData("[logging].[usp_LOG_AppLogs_BulkInsert]")]
        [InlineData("audit.usp_AUD_AuditLog_Insert")]
        public void ValidateStoredProcedureName_AcceptsCanonicalSchemaQualifiedProcedures(string procedureName)
        {
            var exception = Record.Exception(() => SqlHelper.ValidateStoredProcedureName(procedureName));
            Assert.Null(exception);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("SELECT * FROM auth.Users")]
        [InlineData("DELETE FROM fee.StudentDemands")]
        [InlineData("auth.usp_AUTH_HealthCheck; DROP TABLE auth.Users")]
        [InlineData("usp_AUTH_HealthCheck")]
        [InlineData("dbo.sp_UntrustedPrefix")]
        [InlineData("auth.usp_Test -- comment")]
        public async Task ExecuteMethods_RejectNonStoredProcedureOrMalformedNamesBeforeConnecting(string invalidInput)
        {
            var helper = new SqlHelper(Options.Create(new DatabaseOptions
            {
                DefaultConnection = "Server=localhost;Database=CMS_Dev;Trusted_Connection=True;"
            }));

            await Assert.ThrowsAsync<ArgumentException>(() => helper.ExecuteNonQueryAsync(invalidInput));
            await Assert.ThrowsAsync<ArgumentException>(() => helper.ExecuteScalarAsync<int>(invalidInput));
            await Assert.ThrowsAsync<ArgumentException>(() => helper.ExecuteSingleAsync(invalidInput, _ => 1));
            await Assert.ThrowsAsync<ArgumentException>(() => helper.ExecuteReaderAsync(invalidInput, _ => 1));
            await Assert.ThrowsAsync<ArgumentException>(() => helper.ExecutePagedAsync(invalidInput, _ => 1));
        }
    }
}
