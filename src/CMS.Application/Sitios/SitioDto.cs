namespace CMS.Application.Sitios
{
    public class SitioDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public bool RequiereAutenticacion { get; set; }
        public bool Activo { get; set; }
    }
}
