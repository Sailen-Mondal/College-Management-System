// Author: Anushka
// Date: 2026-12-02
// Purpose: Email (Brevo SMTP or dev sandbox) and SMS (In-App SMS Sandbox) delivery channels for outbox jobs.

using System.Net;
using System.Net.Mail;
using CMS.DataAccess.Communication;
using Microsoft.Extensions.Options;

namespace CMS.Business.Communication
{
    public interface IEmailChannelSender
    {
        Task SendAsync(
            string recipientEmail,
            string subject,
            string body,
            CancellationToken cancellationToken = default);
    }

    public interface ISmsChannelSender
    {
        Task SendAsync(
            long? outboxJobId,
            string recipientMobile,
            string messageText,
            string jobType,
            string? dltTemplateId,
            string? correlationId,
            CancellationToken cancellationToken = default);
    }

    public interface IInAppChannelSender
    {
        Task<int> SendAsync(
            long? outboxJobId,
            string recipient,
            string title,
            string message,
            string category,
            string? linkUrl,
            string? correlationId,
            CancellationToken cancellationToken = default);
    }

    public sealed class SmtpEmailChannelSender : IEmailChannelSender
    {
        private readonly IOptionsMonitor<NotificationOptions> _options;

        public SmtpEmailChannelSender(IOptionsMonitor<NotificationOptions> options)
        {
            ArgumentNullException.ThrowIfNull(options);
            _options = options;
        }

        public async Task SendAsync(
            string recipientEmail,
            string subject,
            string body,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(recipientEmail))
            {
                throw new ArgumentException("Recipient email is required.", nameof(recipientEmail));
            }

            var smtp = _options.CurrentValue.Smtp;
            if (!smtp.Enabled || string.IsNullOrWhiteSpace(smtp.Host))
            {
                // Dev/Sandbox mode: allow outbox pipeline to verify cleanly when SMTP credentials are omitted.
                return;
            }

            using var message = new MailMessage
            {
                From = new MailAddress(smtp.FromAddress, smtp.FromDisplayName),
                Subject = string.IsNullOrWhiteSpace(subject) ? "College Management System Notification" : subject,
                Body = body,
                IsBodyHtml = false
            };
            message.To.Add(new MailAddress(recipientEmail.Trim()));

            using var client = new SmtpClient(smtp.Host, smtp.Port)
            {
                EnableSsl = smtp.UseSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            if (!string.IsNullOrWhiteSpace(smtp.Username))
            {
                client.Credentials = new NetworkCredential(smtp.Username, smtp.Password);
            }

            await client.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
        }
    }

    public sealed class SmsSandboxChannelSender : ISmsChannelSender
    {
        private readonly ICommunicationRepository _repository;

        public SmsSandboxChannelSender(ICommunicationRepository repository)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
        }

        public Task SendAsync(
            long? outboxJobId,
            string recipientMobile,
            string messageText,
            string jobType,
            string? dltTemplateId,
            string? correlationId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(recipientMobile))
            {
                throw new ArgumentException("Recipient mobile is required.", nameof(recipientMobile));
            }

            var safeText = string.IsNullOrWhiteSpace(messageText) ? jobType : messageText.Trim();
            if (safeText.Length > 1000)
            {
                safeText = safeText[..1000];
            }

            return _repository.InsertSmsSandboxAsync(
                outboxJobId,
                recipientMobile.Trim(),
                safeText,
                jobType,
                dltTemplateId,
                correlationId,
                cancellationToken);
        }
    }

    public sealed class InAppChannelSender : IInAppChannelSender
    {
        private readonly IInAppNotificationRepository _repository;

        public InAppChannelSender(IInAppNotificationRepository repository)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
        }

        public Task<int> SendAsync(
            long? outboxJobId,
            string recipient,
            string title,
            string message,
            string category,
            string? linkUrl,
            string? correlationId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(recipient))
            {
                throw new ArgumentException("In-app recipient is required.", nameof(recipient));
            }

            var safeTitle = string.IsNullOrWhiteSpace(title) ? "CMS Notification" : title.Trim();
            if (safeTitle.Length > 200)
            {
                safeTitle = safeTitle[..200];
            }

            var safeMessage = string.IsNullOrWhiteSpace(message) ? safeTitle : message.Trim();
            if (safeMessage.Length > 1000)
            {
                safeMessage = safeMessage[..1000];
            }

            var safeCategory = string.IsNullOrWhiteSpace(category) ? "System" : category.Trim();
            if (safeCategory.Length > 40)
            {
                safeCategory = safeCategory[..40];
            }

            return _repository.MaterializeFromOutboxAsync(
                outboxJobId,
                recipient.Trim(),
                safeTitle,
                safeMessage,
                safeCategory,
                linkUrl,
                correlationId,
                cancellationToken);
        }
    }
}
