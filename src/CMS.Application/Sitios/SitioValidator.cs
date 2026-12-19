using FluentValidation;

namespace CMS.Application.Sitios
{
    public class SitioValidator : AbstractValidator<SitioDto>
    {
        public SitioValidator()
        {
            RuleFor(x => x.Nombre)
                .NotEmpty().WithMessage("El nombre es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre no puede superar los 100 caracteres.");

            RuleFor(x => x.Clave)
                .NotEmpty().WithMessage("La clave es obligatoria.")
                .MaximumLength(50).WithMessage("La clave no puede superar los 50 caracteres.")
                .Matches("^[a-z0-9-]+$").WithMessage("La clave solo admite minúsculas, números y guiones.");

            RuleFor(x => x.Descripcion)
                .MaximumLength(500).WithMessage("La descripción no puede superar los 500 caracteres.");
        }
    }
}
