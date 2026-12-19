using CMS.Domain.Common;

namespace CMS.Domain.Entities
{
    public class Sitio : BaseEntity
    {
        public string Nombre { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool RequiereAutenticacion { get; set; }
    }
}
