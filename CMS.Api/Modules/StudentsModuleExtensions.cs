// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Student Information System (PRD Section 7.4).

using CMS.Api.Controllers.Students;
using CMS.Business.Common;
using CMS.Business.Students;
using CMS.DataAccess.Students;
using CMS.Models.Students;
using FluentValidation;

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

            services.AddScoped<IStudentRepository, SqlStudentRepository>();
            services.AddScoped<StudentService>();
            services.AddScoped<IStudentService>(sp => sp.GetRequiredService<StudentService>());
            services.AddScoped<IStudentEnrolmentService>(sp => sp.GetRequiredService<StudentService>());
            services.AddScoped<IValidator<UpsertStudentRequest>, UpsertStudentValidator>();
            services.AddScoped<IValidator<BulkPromoteStudentsRequest>, BulkPromoteValidator>();
            services.AddScoped<IValidator<IssueCertificateRequest>, IssueCertificateValidator>();
            return services;
        }
    }
}
