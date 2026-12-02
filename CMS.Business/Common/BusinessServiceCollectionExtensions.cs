// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Dependency injection registration for shared CMS.Business reporting and cross-cutting services.

using CMS.Business.Reporting;
using Microsoft.Extensions.DependencyInjection;

namespace CMS.Business.Common
{
    public static class BusinessServiceCollectionExtensions
    {
        public static IServiceCollection AddCmsBusinessCore(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<IPdfDocumentRenderer, QuestPdfDocumentRenderer>();
            services.AddSingleton<IExcelExporter, ClosedXmlExcelExporter>();

            return services;
        }
    }
}
