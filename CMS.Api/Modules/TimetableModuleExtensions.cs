// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Timetable (PRD Section 7.6).

namespace CMS.Api.Modules
{
    public static class TimetableModuleExtensions
    {
        public static IServiceCollection AddTimetableModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
