// Author: Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook for Communication & Outbox Core (PRD Section 7.12, free-tier embedded drain).

using CMS.Api.Controllers.Communication;
using CMS.Business.Communication;
using CMS.Models.Communication;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class CommunicationModuleExtensions
    {
        public static IServiceCollection AddCommunicationModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddCommunicationCoreServices(configuration);

            services.AddScoped<IValidator<UpsertNotificationTemplateRequest>, UpsertNotificationTemplateValidator>();
            services.AddScoped<IValidator<EnqueueTemplatedNotificationRequest>, EnqueueTemplatedNotificationValidator>();
            services.AddScoped<IValidator<EnqueueRawNotificationRequest>, EnqueueRawNotificationValidator>();

            if (configuration?.GetValue<bool>("Outbox:RunEmbeddedInApi") == true)
            {
                services.AddHostedService<EmbeddedOutboxHostedService>();
            }

            return services;
        }
    }
}
