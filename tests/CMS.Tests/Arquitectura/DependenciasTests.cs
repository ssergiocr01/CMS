using CMS.Application.Sitios;
using CMS.Domain.Common;
using System.Reflection;

namespace CMS.Tests.Arquitectura
{
    public class DependenciasTests
    {
        private static readonly Assembly Domain = typeof(BaseEntity).Assembly;
        private static readonly Assembly Application = typeof(SitioDto).Assembly;

        private static IEnumerable<string> Referencias(Assembly assembly) =>
            assembly.GetReferencedAssemblies().Select(a => a.Name!);

        [Theory]
        [InlineData("CMS.Application")]
        [InlineData("CMS.Infrastructure")]
        [InlineData("CMS.Web")]
        public void Domain_NoDependeDeOtrasCapas(string capa)
        {
            Assert.DoesNotContain(capa, Referencias(Domain));
        }

        [Theory]
        [InlineData("CMS.Infrastructure")]
        [InlineData("CMS.Web")]
        [InlineData("Dapper")]
        [InlineData("Microsoft.Data.SqlClient")]
        public void Application_NoDependeDeInfraestructuraNiWeb(string ensamblado)
        {
            Assert.DoesNotContain(ensamblado, Referencias(Application));
        }
    }
}
