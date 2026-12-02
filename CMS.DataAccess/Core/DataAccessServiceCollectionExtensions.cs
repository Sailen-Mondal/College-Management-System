// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Dependency injection registration for CMS.DataAccess core helpers and repositories.

using CMS.DataAccess.Audit;
using CMS.DataAccess.Communication;
using CMS.DataAccess.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CMS.DataAccess.Core
{
    public static class DataAccessServiceCollectionExtensions
    {
        public static IServiceCollection AddCmsDataAccess(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<DatabaseOptions>(options =>
            {
                configuration.GetSection(DatabaseOptions.SectionName).Bind(options);

                // Allow standard ASP.NET ConnectionStrings section to populate defaults when Database section omits them.
                if (string.IsNullOrWhiteSpace(options.DefaultConnection))
                {
                    options.DefaultConnection = configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
                }

                if (string.IsNullOrWhiteSpace(options.LogWriterConnection))
                {
                    options.LogWriterConnection = configuration.GetConnectionString("LogWriterConnection") ?? string.Empty;
                }
            });

            services.AddSingleton<ISqlHelper, SqlHelper>();
            services.AddSingleton<ISqlAppLogWriter, SqlAppLogWriter>();
            services.AddScoped<ISystemHealthRepository, SqlSystemHealthRepository>();
            services.AddScoped<IAuditRepository, SqlAuditRepository>();
            services.AddSingleton<IOutboxRepository, SqlOutboxRepository>();

            return services;
        }
    }
}
