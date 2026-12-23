using CMS.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace CMS.Web.Seguridad
{
    public static class InicializadorSeguridad
    {
        public const string RolAdministrador = "Administrador";

        public static async Task CrearAdministradorAsync(IServiceProvider servicios)
        {
            await using var scope = servicios.CreateAsyncScope();
            var proveedor = scope.ServiceProvider;

            var configuracion = proveedor.GetRequiredService<IConfiguration>();
            var logger = proveedor.GetRequiredService<ILogger<Program>>();
            var userManager = proveedor.GetRequiredService<UserManager<Usuario>>();

            var seccion = configuracion.GetSection("AdministradorInicial");
            var nombreUsuario = seccion["NombreUsuario"];
            var contrasena = seccion["Contrasena"];

            if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(contrasena))
            {
                logger.LogWarning("No se configuro 'AdministradorInicial'. No se creará el administrador");
                return;
            }

            if (await userManager.FindByEmailAsync(nombreUsuario) is not null)
                return;

            var administrador = new Usuario
            {
                NombreUsuario = nombreUsuario,
                Correo = seccion["Correo"] ?? string.Empty,
                NombreCompleto = seccion["NombreCompleto"] ?? "Administrador",
                CorreoConfirmado = true,
                CreadoPor = "sistema"
            };

            var resultado = await userManager.CreateAsync(administrador, contrasena);
            if (!resultado.Succeeded)
            {
                logger.LogError("No se pudo crear el administrador: {Errores}",
                        string.Join(" ", resultado.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(administrador, RolAdministrador);
            logger.LogInformation("Administrador '{Usuario}' creado.", nombreUsuario);
        }
    }
}