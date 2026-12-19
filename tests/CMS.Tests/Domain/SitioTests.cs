using CMS.Domain.Entities;

namespace CMS.Tests.Domain
{
    public class SitioTests
    {
        [Fact]
        public void NuevoSitio_EstaActivoPorDefecto()
        {
            var sitio = new Sitio();

            Assert.True(sitio.Activo);
        }

        [Fact]
        public void NuevoSitio_NoRequiereAutenticacionPorDefecto()
        {
            var sitio = new Sitio();

            Assert.False(sitio.RequiereAutenticacion);
        }
    }
}
