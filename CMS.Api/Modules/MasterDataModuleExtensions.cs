// Author: Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Master Data & Configuration (PRD Section 7.2).

using CMS.Api.Controllers.MasterData;
using CMS.Business.MasterData;
using CMS.DataAccess.MasterData;
using CMS.Models.MasterData;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class MasterDataModuleExtensions
    {
        public static IServiceCollection AddMasterDataModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.AddScoped<IMasterDataRepository, SqlMasterDataRepository>();
            services.AddScoped<IMasterDataService, MasterDataService>();
            services.AddScoped<IMasterBulkImportService, MasterBulkImportService>();

            services.AddScoped<IValidator<UpsertInstitutionProfileRequest>, UpsertInstitutionProfileValidator>();
            services.AddScoped<IValidator<UpsertAcademicYearRequest>, UpsertAcademicYearValidator>();
            services.AddScoped<IValidator<UpdateAcademicYearStateRequest>, UpdateAcademicYearStateValidator>();
            services.AddScoped<IValidator<UpsertSemesterRequest>, UpsertSemesterValidator>();
            services.AddScoped<IValidator<UpsertDepartmentRequest>, UpsertDepartmentValidator>();
            services.AddScoped<IValidator<UpsertProgramRequest>, UpsertProgramValidator>();
            services.AddScoped<IValidator<UpsertCourseRequest>, UpsertCourseValidator>();
            services.AddScoped<IValidator<UpsertSectionRequest>, UpsertSectionValidator>();
            services.AddScoped<IValidator<UpsertRegulationRequest>, UpsertRegulationValidator>();
            services.AddScoped<IValidator<UpsertGradingSchemeEntryRequest>, UpsertGradingSchemeEntryValidator>();
            services.AddScoped<IValidator<UpsertFeeHeadRequest>, UpsertFeeHeadValidator>();
            services.AddScoped<IValidator<UpsertHolidayRequest>, UpsertHolidayValidator>();

            return services;
        }
    }
}
