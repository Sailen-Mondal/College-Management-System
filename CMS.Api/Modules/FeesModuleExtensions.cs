// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Fees & Finance (PRD Section 7.9, Sprint 3/4 Fee contracts).

using CMS.Api.Controllers.Fees;
using CMS.Business.Common;
using CMS.Business.Fees;
using CMS.DataAccess.Fees;
using CMS.Models.Fees;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class FeesModuleExtensions
    {
        public static IServiceCollection AddFeesModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            if (configuration != null)
            {
                services.Configure<FeeOptions>(configuration.GetSection(FeeOptions.SectionName));
            }

            services.AddScoped<IFeeRepository, SqlFeeRepository>();
            services.AddScoped<FeeService>();
            services.AddScoped<IFeeService>(sp => sp.GetRequiredService<FeeService>());
            services.AddScoped<IFeeDuesGateway>(sp => sp.GetRequiredService<FeeService>());
            services.AddScoped<IFeeDemandIssuer>(sp => sp.GetRequiredService<FeeService>());
            services.AddScoped<IValidator<UpsertFeeStructureRequest>, UpsertFeeStructureValidator>();
            services.AddScoped<IValidator<RecordFeePaymentRequest>, RecordFeePaymentValidator>();
            return services;
        }
    }
}
