// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Student and Parent Portal (PRD Section 7.13).

using CMS.Business.Portal;
using CMS.DataAccess.Portal;

namespace CMS.Api.Modules
{
    public static class PortalModuleExtensions
    {
        public static IServiceCollection AddPortalModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.AddScoped<IPortalRepository, SqlPortalRepository>();
            services.AddScoped<IPortalService, PortalService>();
            return services;
        }
    }
}
