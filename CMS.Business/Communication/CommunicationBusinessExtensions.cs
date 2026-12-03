// Author: Anushka
// Date: 2026-12-02
// Purpose: Registers Communication Outbox DataAccess and Business services for CMS.Api and CMS.Worker.

using CMS.Business.Common;
using CMS.DataAccess.Communication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CMS.Business.Communication
{
    public static class CommunicationBusinessExtensions
    {
        public static IServiceCollection AddCommunicationCoreServices(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);

            if (configuration != null)
            {
                services.Configure<NotificationOptions>(configuration.GetSection(NotificationOptions.SectionName));
            }
            else
            {
                services.Configure<NotificationOptions>(_ => { });
            }

            services.AddSingleton<ICommunicationRepository, SqlCommunicationRepository>();
            services.AddSingleton<IInAppNotificationRepository, SqlInAppNotificationRepository>();
            services.AddSingleton<NotificationDispatcher>();
            services.AddSingleton<INotificationDispatcher>(sp => sp.GetRequiredService<NotificationDispatcher>());
            services.AddSingleton<ITemplatedNotificationService>(sp => sp.GetRequiredService<NotificationDispatcher>());
            services.AddSingleton<IEmailChannelSender, SmtpEmailChannelSender>();
            services.AddSingleton<ISmsChannelSender, SmsSandboxChannelSender>();
            services.AddSingleton<IInAppChannelSender, InAppChannelSender>();
            services.AddSingleton<IOutboxJobProcessor, OutboxJobProcessor>();
            services.AddSingleton<IOutboxDrainCoordinator, OutboxDrainCoordinator>();

            return services;
        }

        public static IServiceCollection AddCommunicationWorkspaceServices(this IServiceCollection services)
        {
            ArgumentNullException.ThrowIfNull(services);

            services.AddSingleton<INoticeRepository, SqlNoticeRepository>();
            services.AddSingleton<IAcademicEventRepository, SqlAcademicEventRepository>();
            services.AddSingleton<IHelpdeskRepository, SqlHelpdeskRepository>();

            services.AddScoped<INoticeService, NoticeService>();
            services.AddScoped<IInAppNotificationService, InAppNotificationService>();
            services.AddScoped<IAcademicEventService, AcademicEventService>();
            services.AddScoped<IHelpdeskService, HelpdeskService>();

            return services;
        }
    }
}
