// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Exams & Results (PRD Section 7.8).

using CMS.Api.Controllers.Exams;
using CMS.Business.Exams;
using CMS.DataAccess.Exams;
using CMS.Models.Exams;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class ExamsModuleExtensions
    {
        public static IServiceCollection AddExamsModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.AddScoped<IExamRepository, SqlExamRepository>();
            services.AddScoped<IExamService, ExamService>();
            services.AddScoped<IValidator<UpsertExamDateSheetRequest>, UpsertDateSheetValidator>();
            services.AddScoped<IValidator<SaveExamMarkRequest>, SaveExamMarkValidator>();
            return services;
        }
    }
}
