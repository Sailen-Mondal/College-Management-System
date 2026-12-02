// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Hostel & Transport (PRD Section 7.11).

namespace CMS.Api.Modules
{
    public static class HostelTransportModuleExtensions
    {
        public static IServiceCollection AddHostelTransportModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
