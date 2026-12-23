using Microsoft.Data.SqlClient;
using System.Data;

namespace CMS.Infrastructure.Persistence
{
    public sealed class DbSession : IDisposable, IAsyncDisposable
    {
        private readonly string _connectionString;
        private SqlConnection? _connection;

        public DbSession(string connectionString)
        {
            _connectionString = connectionString;
        }

        public SqlTransaction? Transaction { get; internal set; }

        public async Task<SqlConnection> GetConnectionAsync(CancellationToken ct = default)
        {
            _connection ??= new SqlConnection(_connectionString);

            if(_connection.State !=  ConnectionState.Open)
                await _connection.OpenAsync(ct);

            return _connection;
        }

        public void Dispose()
        {
            Transaction?.Dispose();
            _connection?.Dispose();
        }

        public async ValueTask DisposeAsync()
        {
            if (Transaction is not null)
                await Transaction.DisposeAsync();

            if(_connection is not null)
                await _connection.DisposeAsync();
        }
    }
}
