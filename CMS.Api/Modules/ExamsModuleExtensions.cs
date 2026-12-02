// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Examinations & Results (PRD Section 7.8).

namespace CMS.Api.Modules
{
    public static class ExamsModuleExtensions
    {
        public static IServiceCollection AddExamsModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
