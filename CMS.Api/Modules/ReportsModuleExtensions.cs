// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Reports, Dashboards, Audit & DPDP (PRD Section 7.14).

using CMS.Api.Controllers.Reports;
using CMS.Business.Audit;
using CMS.Business.Common;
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

            return services;
        }
    }
}
