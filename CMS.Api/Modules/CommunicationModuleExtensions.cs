// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook and RBAC policies for Module 12 Communication (FR-COM-01..04, Outbox, Notices, Events, Helpdesk).

using CMS.Api.Controllers.Communication;
using CMS.Business.Communication;
using CMS.Models.Common;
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
            services.AddCommunicationWorkspaceServices();

            services.AddScoped<IValidator<UpsertNotificationTemplateRequest>, UpsertNotificationTemplateValidator>();
            services.AddScoped<IValidator<EnqueueTemplatedNotificationRequest>, EnqueueTemplatedNotificationValidator>();
            services.AddScoped<IValidator<EnqueueRawNotificationRequest>, EnqueueRawNotificationValidator>();
            services.AddScoped<IValidator<UpsertNoticeRequest>, UpsertNoticeValidator>();
            services.AddScoped<IValidator<UpdateNoticeStatusRequest>, UpdateNoticeStatusValidator>();
            services.AddScoped<IValidator<CreateInAppNotificationRequest>, CreateInAppNotificationValidator>();
            services.AddScoped<IValidator<UpsertAcademicEventRequest>, UpsertAcademicEventValidator>();
            services.AddScoped<IValidator<UpdateAcademicEventStatusRequest>, UpdateAcademicEventStatusValidator>();
            services.AddScoped<IValidator<CreateHelpdeskTicketRequest>, CreateHelpdeskTicketValidator>();
            services.AddScoped<IValidator<AddHelpdeskCommentRequest>, AddHelpdeskCommentValidator>();
            services.AddScoped<IValidator<UpdateHelpdeskTicketStatusRequest>, UpdateHelpdeskTicketStatusValidator>();

            services.AddAuthorization(options =>
            {
                options.AddPolicy("RequireCommManage", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD));
            });

            if (configuration?.GetValue<bool>("Outbox:RunEmbeddedInApi") == true)
            {
                services.AddHostedService<EmbeddedOutboxHostedService>();
            }

            return services;
        }
    }
}
