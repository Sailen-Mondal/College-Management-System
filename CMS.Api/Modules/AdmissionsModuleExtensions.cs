// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Admissions (PRD Section 7.3).

using CMS.Api.Controllers.Admissions;
using CMS.Business.Admissions;
using CMS.Business.Common;
using CMS.DataAccess.Admissions;
using CMS.Models.Admissions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CMS.Api.Modules
{
    public static class AdmissionsModuleExtensions
    {
        public static IServiceCollection AddAdmissionsModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.TryAddSingleton<IFileStorageService, LocalDiskFileStorageService>();
            services.TryAddSingleton<IAntivirusScanner, MagicByteAntivirusScanner>();
            services.AddScoped<IAdmissionsRepository, SqlAdmissionsRepository>();
            services.AddScoped<IAdmissionsService, AdmissionsService>();
            services.AddScoped<IValidator<UpsertAdmissionCycleRequest>, UpsertAdmissionCycleValidator>();
            services.AddScoped<IValidator<SubmitApplicationRequest>, SubmitApplicationValidator>();
            return services;
        }
    }
}
