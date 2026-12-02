// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Library (PRD Section 7.10).

namespace CMS.Api.Modules
{
    public static class LibraryModuleExtensions
    {
        public static IServiceCollection AddLibraryModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
