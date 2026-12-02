// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Fees & Finance (PRD Section 7.9).

namespace CMS.Api.Modules
{
    public static class FeesModuleExtensions
    {
        public static IServiceCollection AddFeesModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
