// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Student & Parent Portal (PRD Section 7.13).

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
            return services;
        }
    }
}
