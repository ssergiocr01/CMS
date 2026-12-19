using CMS.Domain.Common;

namespace CMS.Domain.Entities
{
    public class Rol : BaseEntity
    {
        public string Nombre { get; set; } = string.Empty;
        public string NombreNormalizado { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public string? ConcurrencyStamp { get; set; } = Guid.NewGuid().ToString();
    }
}
