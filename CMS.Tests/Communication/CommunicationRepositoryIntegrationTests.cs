// Author: Anushka
// Date: 2026-12-02
// Purpose: LocalDB end-to-end integration test verifying seeded comm templates, outbox enqueue, drain, and SMS sandbox log.

using CMS.Business.Communication;
using CMS.DataAccess.Communication;
using CMS.DataAccess.Core;
using CMS.Models.Communication;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Communication
{
    public sealed class CommunicationRepositoryIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task TemplatedSmsAlert_EnqueuesAndDrainsIntoSmsSandboxOnLocalDb()
        {
            var sqlHelper = new SqlHelper(
                Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));

            var commRepo = new SqlCommunicationRepository(sqlHelper);
            var outboxRepo = new SqlOutboxRepository(sqlHelper);

            var templates = await commRepo.ListTemplatesAsync(activeOnly: true);
            Assert.Contains(templates, t => t.TemplateCode == "AUTH_PASSWORD_RESET_OTP");
            Assert.Contains(templates, t => t.TemplateCode == "ATT_LOW_ATTENDANCE_ALERT");

            var correlationId = $"it-sms-{Guid.NewGuid():N}"[..24];
            var dispatcher = new NotificationDispatcher(commRepo);
            var jobId = await dispatcher.EnqueueFromTemplateAsync(new EnqueueTemplatedNotificationRequest
            {
                TemplateCode = "ATT_LOW_ATTENDANCE_ALERT",
                Recipient = "+919830012345",
                Tokens = new Dictionary<string, string>
                {
                    ["StudentName"] = "Priya Sen",
                    ["CourseCode"] = "CS101",
                    ["Percentage"] = "68.5"
                },
                CorrelationId = correlationId
            });

            Assert.True(jobId > 0);

            var optionsMonitor = new StaticOptionsMonitor<NotificationOptions>(new NotificationOptions());
            var processor = new OutboxJobProcessor(
                new SmtpEmailChannelSender(optionsMonitor),
                new SmsSandboxChannelSender(commRepo));
            var coordinator = new OutboxDrainCoordinator(outboxRepo, processor);

            var drainResult = await coordinator.DrainBatchAsync(50, "it-worker-localdb", 120);
            Assert.True(drainResult.SucceededCount >= 1);

            var sandboxRows = await commRepo.ListSmsSandboxAsync(recipientMobile: "+919830012345", maxRows: 20);
            var delivered = sandboxRows.FirstOrDefault(r => r.CorrelationId == correlationId);
            Assert.NotNull(delivered);
            Assert.Equal(jobId, delivered.OutboxJobId);
            Assert.Contains("Priya Sen", delivered.MessageText);
            Assert.Contains("CS101", delivered.MessageText);
            Assert.Equal("DLT-TMPL-ATT-75", delivered.DltTemplateId);
        }

        private sealed class StaticOptionsMonitor<T> : IOptionsMonitor<T>
        {
            public StaticOptionsMonitor(T currentValue)
            {
                CurrentValue = currentValue;
            }

            public T CurrentValue { get; }

            public T Get(string? name) => CurrentValue;

            public IDisposable? OnChange(Action<T, string?> listener) => null;
        }
    }
}
