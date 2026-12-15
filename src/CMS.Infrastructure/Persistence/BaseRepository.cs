using System.Data;
using Dapper;

namespace CMS.Infrastructure.Persistence;

public abstract class BaseRepository
{
    private readonly DbSession _session;

    protected BaseRepository(DbSession session)
    {
        _session = session;
    }

    protected async Task<IEnumerable<T>> QueryAsync<T>(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.QueryAsync<T>(Comando(procedimiento, parametros, ct));
    }

    protected async Task<T?> QuerySingleOrDefaultAsync<T>(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<T>(Comando(procedimiento, parametros, ct));
    }

    protected async Task<int> ExecuteAsync(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.ExecuteAsync(Comando(procedimiento, parametros, ct));
    }

    protected async Task<T?> ExecuteScalarAsync<T>(string procedimiento, object? parametros = null, CancellationToken ct = default)
    {
        var connection = await _session.GetConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<T>(Comando(procedimiento, parametros, ct));
    }

    private CommandDefinition Comando(string procedimiento, object? parametros, CancellationToken ct) =>
        new(procedimiento, parametros, _session.Transaction,
            commandType: CommandType.StoredProcedure, cancellationToken: ct);
}