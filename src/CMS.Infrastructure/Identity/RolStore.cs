using CMS.Domain.Entities;
using CMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace CMS.Infrastructure.Identity;

public sealed class RolStore : BaseRepository, IRoleStore<Rol>
{
    private readonly IdentityErrorDescriber _errores;

    public RolStore(DbSession session, IdentityErrorDescriber errores) : base(session)
    {
        _errores = errores;
    }

    public async Task<IdentityResult> CreateAsync(Rol role, CancellationToken ct)
    {
        role.ConcurrencyStamp ??= Guid.NewGuid().ToString();

        role.Id = await ExecuteScalarAsync<int>("seg.usp_Rol_Insertar", new
        {
            role.Nombre,
            role.NombreNormalizado,
            role.Descripcion,
            role.ConcurrencyStamp,
            role.CreadoPor
        }, ct);

        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(Rol role, CancellationToken ct)
    {
        var sello = Guid.NewGuid().ToString();

        var filas = await ExecuteScalarAsync<int>("seg.usp_Rol_Actualizar", new
        {
            role.Id,
            role.Nombre,
            role.NombreNormalizado,
            role.Descripcion,
            ConcurrencyStampActual = role.ConcurrencyStamp,
            ConcurrencyStampNuevo = sello,
            role.ModificadoPor
        }, ct);

        if (filas == 0)
            return IdentityResult.Failed(_errores.ConcurrencyFailure());

        role.ConcurrencyStamp = sello;
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(Rol role, CancellationToken ct)
    {
        await ExecuteScalarAsync<int>("seg.usp_Rol_CambiarEstado",
            new { role.Id, Activo = false, role.ModificadoPor }, ct);

        role.Activo = false;
        return IdentityResult.Success;
    }

    public Task<Rol?> FindByIdAsync(string roleId, CancellationToken ct) =>
        int.TryParse(roleId, out var id)
            ? QuerySingleOrDefaultAsync<Rol>("seg.usp_Rol_ObtenerPorId", new { Id = id }, ct)
            : Task.FromResult<Rol?>(null);

    public Task<Rol?> FindByNameAsync(string normalizedRoleName, CancellationToken ct) =>
        QuerySingleOrDefaultAsync<Rol>("seg.usp_Rol_ObtenerPorNombre",
            new { NombreNormalizado = normalizedRoleName }, ct);

    public Task<string> GetRoleIdAsync(Rol role, CancellationToken ct) =>
        Task.FromResult(role.Id.ToString());

    public Task<string?> GetRoleNameAsync(Rol role, CancellationToken ct) =>
        Task.FromResult<string?>(role.Nombre);

    public Task SetRoleNameAsync(Rol role, string? roleName, CancellationToken ct)
    {
        role.Nombre = roleName ?? string.Empty;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedRoleNameAsync(Rol role, CancellationToken ct) =>
        Task.FromResult<string?>(role.NombreNormalizado);

    public Task SetNormalizedRoleNameAsync(Rol role, string? normalizedName, CancellationToken ct)
    {
        role.NombreNormalizado = normalizedName ?? string.Empty;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
    }
}