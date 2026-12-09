// Author: Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook and RBAC policies for Module 06 Timetable (PRD Section 7.6).

using CMS.Api.Controllers.Timetable;
using CMS.Business.Timetable;
using CMS.DataAccess.Timetable;
using CMS.Models.Common;
using CMS.Models.Timetable;
using FluentValidation;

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

            services.AddScoped<ITimetableRepository, SqlTimetableRepository>();
            services.AddScoped<ITimetableService, TimetableService>();

            services.AddScoped<IValidator<UpsertPeriodSlotRequest>, UpsertPeriodSlotValidator>();
            services.AddScoped<IValidator<UpsertRoomRequest>, UpsertRoomValidator>();
            services.AddScoped<IValidator<UpsertTimetableEntryRequest>, UpsertTimetableEntryValidator>();
            services.AddScoped<IValidator<AssignSubstituteRequest>, AssignSubstituteValidator>();
            services.AddScoped<IValidator<UpdateSubstituteStatusRequest>, UpdateSubstituteStatusValidator>();

            services.AddAuthorization(options =>
            {
                options.AddPolicy("RequireTimetableRead", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD,
                        SecurityConstants.FACULTY,
                        SecurityConstants.EXAM_CONTROLLER,
                        SecurityConstants.STUDENT));

                options.AddPolicy("RequireTimetableStaffRead", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD,
                        SecurityConstants.FACULTY,
                        SecurityConstants.EXAM_CONTROLLER));

                options.AddPolicy("RequireTimetableConfigManage", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD));

                options.AddPolicy("RequireTimetableScheduleManage", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD));

                options.AddPolicy("RequireTimetableSubstituteRead", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD,
                        SecurityConstants.FACULTY));
            });

            return services;
        }
    }
}
