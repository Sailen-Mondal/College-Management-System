// Author: Sailen Mondal & Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Reports, Dashboards, Audit, MIS/NAAC, and DPDP (PRD Section 7.14).

using CMS.Api.Controllers.Reports;
using CMS.Business.Audit;
using CMS.Business.Common;
using CMS.Business.Reports;
using CMS.DataAccess.Reports;
using CMS.Models.Audit;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class ReportsModuleExtensions
    {
        public static IServiceCollection AddReportsModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.AddScoped<IAuditService, SqlAuditService>();
            services.AddScoped<IAuditQueryService, AuditQueryService>();
            services.AddScoped<IValidator<AuditLogSearchRequestDto>, AuditLogSearchRequestValidator>();

            services.AddScoped<IMisAndDpdpRepository, SqlMisAndDpdpRepository>();
            services.AddScoped<IMisAndDpdpService, MisAndDpdpService>();

            return services;
        }
    }
}
