// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Reports, Dashboards, Audit & DPDP (PRD Section 7.14).

namespace CMS.Api.Modules
{
    public static class ReportsModuleExtensions
    {
        public static IServiceCollection AddReportsModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
