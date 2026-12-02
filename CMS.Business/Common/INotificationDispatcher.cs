// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Outbox notification enqueueing contract decoupling business modules from email/SMS delivery.

namespace CMS.Business.Common
{
    public sealed class NotificationDispatchRequest
    {
        public string JobType { get; set; } = string.Empty;

        public string Channel { get; set; } = "EMAIL";

        public string Recipient { get; set; } = string.Empty;

        public string? Subject { get; set; }

        public string PayloadJson { get; set; } = "{}";

        public string? CorrelationId { get; set; }

        public DateTime? ScheduledAtUtc { get; set; }
    }

    public interface INotificationDispatcher
    {
        Task<long> EnqueueAsync(
            NotificationDispatchRequest request,
            CancellationToken cancellationToken = default);
    }
}
