// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: ADO.NET stored procedure execution helper enforcing CommandType.StoredProcedure and SP naming rules.

using System.Data;
using System.Text.RegularExpressions;
using CMS.Models.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace CMS.DataAccess.Core
{
    public sealed partial class SqlHelper : ISqlHelper
    {
        private readonly DatabaseOptions _options;

        public SqlHelper(IOptions<DatabaseOptions> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            _options = options.Value;
        }

        public static void ValidateStoredProcedureName(string storedProcedureName)
        {
            if (string.IsNullOrWhiteSpace(storedProcedureName))
            {
                throw new ArgumentException("Stored procedure name cannot be null or empty.", nameof(storedProcedureName));
            }

            if (!StoredProcedureNameRegex().IsMatch(storedProcedureName))
            {
                throw new ArgumentException(
                    $"Invalid stored procedure name '{storedProcedureName}'. Only schema-qualified usp_<Name> procedures are permitted.",
                    nameof(storedProcedureName));
            }
        }

        public Task<int> ExecuteNonQueryAsync(
            string storedProcedureName,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default)
        {
            return ExecuteNonQueryAsync(
                ResolveDefaultConnectionString(),
                storedProcedureName,
                parameters,
                cancellationToken);
        }

        public async Task<int> ExecuteNonQueryAsync(
            string connectionString,
            string storedProcedureName,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default)
        {
            ValidateStoredProcedureName(storedProcedureName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("SQL connection string is not configured.");
            }

            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = CreateStoredProcedureCommand(connection, storedProcedureName, parameters);
            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<T?> ExecuteScalarAsync<T>(
            string storedProcedureName,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default)
        {
            ValidateStoredProcedureName(storedProcedureName);

            await using var connection = new SqlConnection(ResolveDefaultConnectionString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = CreateStoredProcedureCommand(connection, storedProcedureName, parameters);
            var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);

            if (scalar is null || scalar is DBNull)
            {
                return default;
            }

            var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            return (T)Convert.ChangeType(scalar, targetType, System.Globalization.CultureInfo.InvariantCulture);
        }

        public async Task<T?> ExecuteSingleAsync<T>(
            string storedProcedureName,
            Func<SqlDataReader, T> mapper,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default)
        {
            ValidateStoredProcedureName(storedProcedureName);
            ArgumentNullException.ThrowIfNull(mapper);

            await using var connection = new SqlConnection(ResolveDefaultConnectionString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = CreateStoredProcedureCommand(connection, storedProcedureName, parameters);
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken).ConfigureAwait(false);

            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return mapper(reader);
            }

            return default;
        }

        public async Task<IReadOnlyList<T>> ExecuteReaderAsync<T>(
            string storedProcedureName,
            Func<SqlDataReader, T> mapper,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default)
        {
            ValidateStoredProcedureName(storedProcedureName);
            ArgumentNullException.ThrowIfNull(mapper);

            var results = new List<T>();
            await using var connection = new SqlConnection(ResolveDefaultConnectionString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = CreateStoredProcedureCommand(connection, storedProcedureName, parameters);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                results.Add(mapper(reader));
            }

            return results;
        }

        public async Task<PagedResult<T>> ExecutePagedAsync<T>(
            string storedProcedureName,
            Func<SqlDataReader, T> mapper,
            IReadOnlyList<SqlParameter>? parameters = null,
            int pageNumber = 1,
            int pageSize = 25,
            CancellationToken cancellationToken = default)
        {
            ValidateStoredProcedureName(storedProcedureName);
            ArgumentNullException.ThrowIfNull(mapper);

            var items = new List<T>();
            var totalCount = 0;

            await using var connection = new SqlConnection(ResolveDefaultConnectionString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = CreateStoredProcedureCommand(connection, storedProcedureName, parameters);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                items.Add(mapper(reader));
            }

            // Support either a second scalar count result set or an @TotalCount output parameter.
            if (await reader.NextResultAsync(cancellationToken).ConfigureAwait(false)
                && await reader.ReadAsync(cancellationToken).ConfigureAwait(false)
                && !reader.IsDBNull(0))
            {
                totalCount = Convert.ToInt32(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture);
            }
            else if (command.Parameters.Contains("@TotalCount")
                && command.Parameters["@TotalCount"].Value is object outVal
                && outVal is not DBNull)
            {
                totalCount = Convert.ToInt32(outVal, System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                totalCount = items.Count;
            }

            return new PagedResult<T>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize
            };
        }

        public async Task ExecuteInTransactionAsync(
            Func<SqlConnection, SqlTransaction, CancellationToken, Task> work,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(work);

            await using var connection = new SqlConnection(ResolveDefaultConnectionString());
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken).ConfigureAwait(false);
            try
            {
                await work(connection, transaction, cancellationToken).ConfigureAwait(false);
                await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
                throw;
            }
        }

        private string ResolveDefaultConnectionString()
        {
            if (string.IsNullOrWhiteSpace(_options.DefaultConnection))
            {
                throw new InvalidOperationException("Database:DefaultConnection is not configured.");
            }

            return _options.DefaultConnection;
        }

        private SqlCommand CreateStoredProcedureCommand(
            SqlConnection connection,
            string storedProcedureName,
            IReadOnlyList<SqlParameter>? parameters)
        {
            var command = connection.CreateCommand();
            command.CommandText = storedProcedureName;
            command.CommandType = CommandType.StoredProcedure;
            command.CommandTimeout = _options.CommandTimeoutSeconds > 0 ? _options.CommandTimeoutSeconds : 30;

            if (parameters is not null)
            {
                foreach (var parameter in parameters)
                {
                    command.Parameters.Add(parameter);
                }
            }

            return command;
        }

        // Enforce schema.usp_<Name> (optional brackets) so inline SQL cannot pass validation.
        [GeneratedRegex(@"^(\[[a-zA-Z_][a-zA-Z0-9_]*\]|[a-zA-Z_][a-zA-Z0-9_]*)\.(\[usp_[A-Za-z0-9_]+\]|usp_[A-Za-z0-9_]+)$", RegexOptions.CultureInvariant)]
        private static partial Regex StoredProcedureNameRegex();
    }
}
