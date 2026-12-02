// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Null-safe SqlParameter factory helpers for stored procedure calls.

using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlClient.Server;

namespace CMS.DataAccess.Core
{
    public static class SqlParameterHelper
    {
        public static SqlParameter Input(string name, SqlDbType dbType, object? value)
        {
            return new SqlParameter(name, dbType)
            {
                Direction = ParameterDirection.Input,
                Value = value ?? DBNull.Value
            };
        }

        public static SqlParameter InputString(string name, string? value, int maxLength = -1)
        {
            return new SqlParameter(name, SqlDbType.NVarChar, maxLength)
            {
                Direction = ParameterDirection.Input,
                Value = value is null ? DBNull.Value : value
            };
        }

        public static SqlParameter InputInt(string name, int? value)
        {
            return new SqlParameter(name, SqlDbType.Int)
            {
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? value.Value : DBNull.Value
            };
        }

        public static SqlParameter InputBigInt(string name, long? value)
        {
            return new SqlParameter(name, SqlDbType.BigInt)
            {
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? value.Value : DBNull.Value
            };
        }

        public static SqlParameter InputBool(string name, bool? value)
        {
            return new SqlParameter(name, SqlDbType.Bit)
            {
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? value.Value : DBNull.Value
            };
        }

        public static SqlParameter InputDateTime2(string name, DateTime? value, byte scale = 3)
        {
            return new SqlParameter(name, SqlDbType.DateTime2)
            {
                Scale = scale,
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? value.Value : DBNull.Value
            };
        }

        public static SqlParameter OutputInt(string name)
        {
            return new SqlParameter(name, SqlDbType.Int)
            {
                Direction = ParameterDirection.Output
            };
        }

        public static SqlParameter OutputBigInt(string name)
        {
            return new SqlParameter(name, SqlDbType.BigInt)
            {
                Direction = ParameterDirection.Output
            };
        }

        public static SqlParameter Structured(string name, string typeName, IReadOnlyCollection<SqlDataRecord>? rows)
        {
            // SqlClient rejects an empty SqlDataRecord collection; pass null for zero rows so SQL treats it as empty TVP.
            return new SqlParameter(name, SqlDbType.Structured)
            {
                TypeName = typeName,
                Direction = ParameterDirection.Input,
                Value = rows is { Count: > 0 } ? rows : null
            };
        }
    }
}
