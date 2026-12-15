using CMS.Application.Common.Interfaces;
using Microsoft.Data.SqlClient;


namespace CMS.Infrastructure.Persistence
{
    public sealed class UnitOfWork : IUnitOfWork
    {
        private readonly DbSession _session;

        public UnitOfWork(DbSession session)
        {
            _session = session;
        }

        public async Task BeginTransactionAsync(CancellationToken ct = default)
        {
            if(_session.Transaction is not null)
                throw new InvalidOperationException("Ya hay una transacción activa en la sesión.");

            var connection = await _session.GetConnectionAsync(ct);
            _session.Transaction = (SqlTransaction) await connection.BeginTransactionAsync(ct);
        }

        public async Task CommitAsync(CancellationToken ct = default)
        {
            if (_session.Transaction is null)            
                throw new InvalidOperationException("No hay una transacción activa."); 
            
            await _session.Transaction.CommitAsync(ct);
            await _session.Transaction.DisposeAsync();
            _session.Transaction = null;
        }

        public async Task RollbackAsync(CancellationToken ct = default)
        {
            if (_session.Transaction is null)
                return;

            await _session.Transaction.RollbackAsync(ct);
            await _session.Transaction.DisposeAsync();
            _session.Transaction = null;
        }
    }
}
