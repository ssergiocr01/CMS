using CMS.Domain.Common;

namespace CMS.Domain.Entities
{
    public class Usuario : BaseEntity
    {
        public string NombreUsuario { get; set; } = string.Empty;
        public string NombreUsuarioNormalizado { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string CorreoNormalizado { get; set; } = string.Empty;
        public bool CorreoConfirmado { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;
        public string? PasswordHash { get; set; }
        public string? SecurityStamp { get; set; }
        public string? ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString();
        public bool BloqueoHabilitado { get; set; } = true;
        public DateTimeOffset? FinBloqueo { get; set; }
        public int IntentosFallidos { get; set; }
    }
}
