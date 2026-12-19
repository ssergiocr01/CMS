using CMS.Application.Sitios;
using FluentValidation.TestHelper;
using System;
using System.Collections.Generic;
using System.Text;

namespace CMS.Tests.Application
{
    public class SitioValidatorTests
    {
        private readonly SitioValidator _validator = new();

        private static SitioDto SitioValido() => new()
        {
            Nombre = "Intranet",
            Clave = "intranet",
            Descripcion = "Portal interno"
        };

        [Fact]
        public void SitioValido_NoTieneErrores()
        {
            var resultado = _validator.TestValidate(SitioValido());
            resultado.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void NombreVacio_TieneError()
        {
            var dto = SitioValido();
            dto.Nombre = "";

            var resultado = _validator.TestValidate(dto);

            resultado.ShouldHaveValidationErrorFor(x => x.Nombre)
                     .WithErrorMessage("El nombre es obligatorio.");
        }

        [Fact]
        public void NombreDemasiadoLargo_TieneError()
        {
            var dto = SitioValido();
            dto.Nombre = new string('a', 101);

            var resultado = _validator.TestValidate(dto);

            resultado.ShouldHaveValidationErrorFor(x => x.Nombre);
        }

        [Theory]
        [InlineData("")]
        [InlineData("Intranet")]
        [InlineData("sitio web")]
        [InlineData("intranet_2")]
        public void ClaveInvalida_TieneError(string clave)
        {
            var dto = SitioValido();
            dto.Clave = clave;

            var resultado = _validator.TestValidate(dto);

            resultado.ShouldHaveValidationErrorFor(x => x.Clave);
        }

        [Theory]
        [InlineData("web")]
        [InlineData("intranet")]
        [InlineData("recursos-humanos")]
        [InlineData("sitio2")]
        public void ClaveValida_NoTieneError(string clave)
        {
            var dto = SitioValido();
            dto.Clave = clave;

            var resultado = _validator.TestValidate(dto);

            resultado.ShouldNotHaveValidationErrorFor(x => x.Clave);
        }
    }
}
