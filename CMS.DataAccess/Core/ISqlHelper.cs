// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Abstraction for parameterized stored procedure execution over Microsoft.Data.SqlClient.

using CMS.Models.Common;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Core
{
    public interface ISqlHelper
    {
        Task<int> ExecuteNonQueryAsync(
            string storedProcedureName,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default);

        Task<int> ExecuteNonQueryAsync(
            string connectionString,
            string storedProcedureName,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default);

        Task<T?> ExecuteScalarAsync<T>(
            string storedProcedureName,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default);

        Task<T?> ExecuteSingleAsync<T>(
            string storedProcedureName,
            Func<SqlDataReader, T> mapper,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<T>> ExecuteReaderAsync<T>(
            string storedProcedureName,
            Func<SqlDataReader, T> mapper,
            IReadOnlyList<SqlParameter>? parameters = null,
            CancellationToken cancellationToken = default);

        Task<PagedResult<T>> ExecutePagedAsync<T>(
            string storedProcedureName,
            Func<SqlDataReader, T> mapper,
            IReadOnlyList<SqlParameter>? parameters = null,
            int pageNumber = 1,
            int pageSize = 25,
            CancellationToken cancellationToken = default);

        Task ExecuteInTransactionAsync(
            Func<SqlConnection, SqlTransaction, CancellationToken, Task> work,
            CancellationToken cancellationToken = default);
    }
}
