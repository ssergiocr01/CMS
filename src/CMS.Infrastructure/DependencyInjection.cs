using CMS.Application.Common.Interfaces;
using CMS.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace CMS.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructureAsync(this IServiceCollection services, string connectionString)
        {
            services.AddScoped(_ => new DbSession(connectionString));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            return services;
        }
    }
}
