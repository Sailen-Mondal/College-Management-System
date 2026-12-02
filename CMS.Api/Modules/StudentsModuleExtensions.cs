// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Student Information System (PRD Section 7.4).

namespace CMS.Api.Modules
{
    public static class StudentsModuleExtensions
    {
        public static IServiceCollection AddStudentsModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
