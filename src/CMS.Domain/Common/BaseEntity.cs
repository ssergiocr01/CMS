namespace CMS.Domain.Common
{
    public abstract class BaseEntity 
    {
        public int Id { get; set; }
        public bool Activo {get; set;} = true;
        public DateTime FechaCreacion { get; set; }
        public string? CreadoPor { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public string? ModificadoPor { get; set; }
    }
}