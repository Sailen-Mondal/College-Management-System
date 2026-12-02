// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Database connection and execution options bound from configuration for ADO.NET stored procedure calls.

namespace CMS.DataAccess.Core
{
    public sealed class DatabaseOptions
    {
        public const string SectionName = "Database";

        public string DefaultConnection { get; set; } = string.Empty;

        // Dedicated least-privilege writer connection for logging.usp_LOG_AppLogs_BulkInsert (CR #3).
        public string LogWriterConnection { get; set; } = string.Empty;

        public int CommandTimeoutSeconds { get; set; } = 30;
    }
}
