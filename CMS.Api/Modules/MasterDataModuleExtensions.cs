// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Master Data & Configuration (PRD Section 7.2).

namespace CMS.Api.Modules
{
    public static class MasterDataModuleExtensions
    {
        public static IServiceCollection AddMasterDataModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
