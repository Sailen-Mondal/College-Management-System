// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Admissions (PRD Section 7.3).

namespace CMS.Api.Modules
{
    public static class AdmissionsModuleExtensions
    {
        public static IServiceCollection AddAdmissionsModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
