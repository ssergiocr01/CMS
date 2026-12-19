using CMS.Domain.Entities;
using CMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace CMS.Infrastructure.Identity;

public sealed class UsuarioStore :
    BaseRepository,
    IUserPasswordStore<Usuario>,
    IUserEmailStore<Usuario>,
    IUserSecurityStampStore<Usuario>,
    IUserLockoutStore<Usuario>,
    IUserRoleStore<Usuario>
{
    private readonly IdentityErrorDescriber _errores;

    public UsuarioStore(DbSession session, IdentityErrorDescriber errores) : base(session)
    {
        _errores = errores;
    }

    // ---------- IUserStore: crear, actualizar, eliminar y buscar ----------

    public async Task<IdentityResult> CreateAsync(Usuario user, CancellationToken ct)
    {
        user.ConcurrencyStamp ??= Guid.NewGuid().ToString();

        user.Id = await ExecuteScalarAsync<int>("seg.usp_Usuario_Insertar", new
        {
            user.NombreUsuario,
            user.NombreUsuarioNormalizado,
            user.Correo,
            user.CorreoNormalizado,
            user.CorreoConfirmado,
            user.NombreCompleto,
            user.PasswordHash,
            user.SecurityStamp,
            user.ConcurrencyStamp,
            user.BloqueoHabilitado,
            user.FinBloqueo,
            user.IntentosFallidos,
            user.CreadoPor
        }, ct);

        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(Usuario user, CancellationToken ct)
    {
        var sello = Guid.NewGuid().ToString();

        var filas = await ExecuteScalarAsync<int>("seg.usp_Usuario_Actualizar", new
        {
            user.Id,
            user.NombreUsuario,
            user.NombreUsuarioNormalizado,
            user.Correo,
            user.CorreoNormalizado,
            user.CorreoConfirmado,
            user.NombreCompleto,
            user.PasswordHash,
            user.SecurityStamp,
            ConcurrencyStampActual = user.ConcurrencyStamp,
            ConcurrencyStampNuevo = sello,
            user.BloqueoHabilitado,
            user.FinBloqueo,
            user.IntentosFallidos,
            user.ModificadoPor
        }, ct);

        if (filas == 0)
            return IdentityResult.Failed(_errores.ConcurrencyFailure());

        user.ConcurrencyStamp = sello;
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(Usuario user, CancellationToken ct)
    {
        await ExecuteScalarAsync<int>("seg.usp_Usuario_CambiarEstado",
            new { user.Id, Activo = false, user.ModificadoPor }, ct);

        user.Activo = false;
        return IdentityResult.Success;
    }

    public Task<Usuario?> FindByIdAsync(string userId, CancellationToken ct) =>
        int.TryParse(userId, out var id)
            ? QuerySingleOrDefaultAsync<Usuario>("seg.usp_Usuario_ObtenerPorId", new { Id = id }, ct)
            : Task.FromResult<Usuario?>(null);

    public Task<Usuario?> FindByNameAsync(string normalizedUserName, CancellationToken ct) =>
        QuerySingleOrDefaultAsync<Usuario>("seg.usp_Usuario_ObtenerPorNombreUsuario",
            new { NombreUsuarioNormalizado = normalizedUserName }, ct);

    public Task<string> GetUserIdAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.Id.ToString());

    public Task<string?> GetUserNameAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.NombreUsuario);

    public Task SetUserNameAsync(Usuario user, string? userName, CancellationToken ct)
    {
        user.NombreUsuario = userName ?? string.Empty;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedUserNameAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.NombreUsuarioNormalizado);

    public Task SetNormalizedUserNameAsync(Usuario user, string? normalizedName, CancellationToken ct)
    {
        user.NombreUsuarioNormalizado = normalizedName ?? string.Empty;
        return Task.CompletedTask;
    }

    // ---------- IUserPasswordStore ----------

    public Task SetPasswordHashAsync(Usuario user, string? passwordHash, CancellationToken ct)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.PasswordHash);

    public Task<bool> HasPasswordAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.PasswordHash is not null);

    // ---------- IUserEmailStore ----------

    public Task SetEmailAsync(Usuario user, string? email, CancellationToken ct)
    {
        user.Correo = email ?? string.Empty;
        return Task.CompletedTask;
    }

    public Task<string?> GetEmailAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.Correo);

    public Task<bool> GetEmailConfirmedAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.CorreoConfirmado);

    public Task SetEmailConfirmedAsync(Usuario user, bool confirmed, CancellationToken ct)
    {
        user.CorreoConfirmado = confirmed;
        return Task.CompletedTask;
    }

    public Task<Usuario?> FindByEmailAsync(string normalizedEmail, CancellationToken ct) =>
        QuerySingleOrDefaultAsync<Usuario>("seg.usp_Usuario_ObtenerPorCorreo",
            new { CorreoNormalizado = normalizedEmail }, ct);

    public Task<string?> GetNormalizedEmailAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult<string?>(user.CorreoNormalizado);

    public Task SetNormalizedEmailAsync(Usuario user, string? normalizedEmail, CancellationToken ct)
    {
        user.CorreoNormalizado = normalizedEmail ?? string.Empty;
        return Task.CompletedTask;
    }

    // ---------- IUserSecurityStampStore ----------

    public Task SetSecurityStampAsync(Usuario user, string stamp, CancellationToken ct)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public Task<string?> GetSecurityStampAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.SecurityStamp);

    // ---------- IUserLockoutStore ----------

    public Task<DateTimeOffset?> GetLockoutEndDateAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.FinBloqueo);

    public Task SetLockoutEndDateAsync(Usuario user, DateTimeOffset? lockoutEnd, CancellationToken ct)
    {
        user.FinBloqueo = lockoutEnd;
        return Task.CompletedTask;
    }

    public Task<int> IncrementAccessFailedCountAsync(Usuario user, CancellationToken ct)
    {
        user.IntentosFallidos++;
        return Task.FromResult(user.IntentosFallidos);
    }

    public Task ResetAccessFailedCountAsync(Usuario user, CancellationToken ct)
    {
        user.IntentosFallidos = 0;
        return Task.CompletedTask;
    }

    public Task<int> GetAccessFailedCountAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.IntentosFallidos);

    public Task<bool> GetLockoutEnabledAsync(Usuario user, CancellationToken ct) =>
        Task.FromResult(user.BloqueoHabilitado);

    public Task SetLockoutEnabledAsync(Usuario user, bool enabled, CancellationToken ct)
    {
        user.BloqueoHabilitado = enabled;
        return Task.CompletedTask;
    }

    // ---------- IUserRoleStore ----------

    public Task AddToRoleAsync(Usuario user, string normalizedRoleName, CancellationToken ct) =>
        ExecuteScalarAsync<int>("seg.usp_UsuarioRol_Agregar",
            new { UsuarioId = user.Id, RolNombreNormalizado = normalizedRoleName }, ct);

    public Task RemoveFromRoleAsync(Usuario user, string normalizedRoleName, CancellationToken ct) =>
        ExecuteScalarAsync<int>("seg.usp_UsuarioRol_Quitar",
            new { UsuarioId = user.Id, RolNombreNormalizado = normalizedRoleName }, ct);

    public async Task<IList<string>> GetRolesAsync(Usuario user, CancellationToken ct)
    {
        var roles = await QueryAsync<string>("seg.usp_UsuarioRol_ListarRoles",
            new { UsuarioId = user.Id }, ct);
        return roles.ToList();
    }

    public Task<bool> IsInRoleAsync(Usuario user, string normalizedRoleName, CancellationToken ct) =>
        ExecuteScalarAsync<bool>("seg.usp_UsuarioRol_Existe",
            new { UsuarioId = user.Id, RolNombreNormalizado = normalizedRoleName }, ct);

    public async Task<IList<Usuario>> GetUsersInRoleAsync(string normalizedRoleName, CancellationToken ct)
    {
        var usuarios = await QueryAsync<Usuario>("seg.usp_UsuarioRol_ListarUsuarios",
            new { RolNombreNormalizado = normalizedRoleName }, ct);
        return usuarios.ToList();
    }

    public void Dispose()
    {
        // La conexión la cierra DbSession al terminar la petición.
    }
}