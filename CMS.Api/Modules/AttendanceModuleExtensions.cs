// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Attendance (PRD Section 7.7).

namespace CMS.Api.Modules
{
    public static class AttendanceModuleExtensions
    {
        public static IServiceCollection AddAttendanceModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;
            return services;
        }
    }
}
