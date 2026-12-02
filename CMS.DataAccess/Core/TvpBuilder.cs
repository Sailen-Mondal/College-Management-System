// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Reusable SqlDataRecord Table-Valued Parameter (TVP) builder for high-throughput batch stored procedures.

using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlClient.Server;

namespace CMS.DataAccess.Core
{
    public static class TvpBuilder
    {
        public static IReadOnlyList<SqlDataRecord> BuildRecords<T>(
            SqlMetaData[] schema,
            IEnumerable<T> items,
            Action<SqlDataRecord, T> populateRow)
        {
            ArgumentNullException.ThrowIfNull(schema);
            ArgumentNullException.ThrowIfNull(items);
            ArgumentNullException.ThrowIfNull(populateRow);

            var records = new List<SqlDataRecord>();
            foreach (var item in items)
            {
                var record = new SqlDataRecord(schema);
                populateRow(record, item);
                records.Add(record);
            }

            return records;
        }

        public static SqlParameter BuildParameter<T>(
            string parameterName,
            string tvpTypeName,
            SqlMetaData[] schema,
            IEnumerable<T> items,
            Action<SqlDataRecord, T> populateRow)
        {
            var records = BuildRecords(schema, items, populateRow);
            return SqlParameterHelper.Structured(parameterName, tvpTypeName, records);
        }

        public static void SetNullableString(SqlDataRecord record, int ordinal, string? value)
        {
            if (value is null)
            {
                record.SetDBNull(ordinal);
            }
            else
            {
                record.SetString(ordinal, value);
            }
        }

        public static void SetNullableInt64(SqlDataRecord record, int ordinal, long? value)
        {
            if (value.HasValue)
            {
                record.SetInt64(ordinal, value.Value);
            }
            else
            {
                record.SetDBNull(ordinal);
            }
        }
    }
}
