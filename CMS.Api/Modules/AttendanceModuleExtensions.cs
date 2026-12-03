// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Attendance (PRD Section 7.7, v0.4-sprint3-contracts).

using CMS.Api.Controllers.Attendance;
using CMS.Business.Attendance;
using CMS.DataAccess.Attendance;
using CMS.Models.Attendance;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class AttendanceModuleExtensions
    {
        public static IServiceCollection AddAttendanceModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);

            if (configuration != null)
            {
                services.Configure<AttendanceOptions>(configuration.GetSection(AttendanceOptions.SectionName));
            }
            else
            {
                services.Configure<AttendanceOptions>(_ => { });
            }

            services.AddScoped<IAttendanceRepository, SqlAttendanceRepository>();
            services.AddScoped<AttendanceService>();
            services.AddScoped<IAttendanceService>(sp => sp.GetRequiredService<AttendanceService>());
            services.AddScoped<IAttendanceEligibilityReader>(sp => sp.GetRequiredService<AttendanceService>());

            services.AddScoped<IValidator<CapturePeriodAttendanceRequest>, CapturePeriodAttendanceValidator>();
            services.AddScoped<IValidator<CreateCondonationRequest>, CreateCondonationValidator>();
            services.AddScoped<IValidator<ReviewCondonationRequest>, ReviewCondonationValidator>();
            services.AddScoped<IValidator<BiometricBatchImportRequest>, BiometricBatchImportValidator>();

            return services;
        }
    }
}
