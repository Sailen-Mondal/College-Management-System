// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Communication & Notices (PRD Section 7.12).

namespace CMS.Api.Modules
{
    public static class CommunicationModuleExtensions
    {
        public static IServiceCollection AddCommunicationModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
