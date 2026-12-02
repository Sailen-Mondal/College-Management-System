// Author: Anushka
// Date: 2026-12-02
// Purpose: Unit tests for NotificationDispatcher token rendering, validation, and outbox queueing.

using CMS.Business.Common;
using CMS.Business.Communication;
using CMS.DataAccess.Communication;
using CMS.Models.Communication;
using Moq;
using Xunit;

namespace CMS.Tests.Communication
{
    public sealed class NotificationDispatcherTests
    {
        [Fact]
        public async Task EnqueueAsync_RejectsUnsupportedChannel()
        {
            var repoMock = new Mock<ICommunicationRepository>(MockBehavior.Strict);
            var dispatcher = new NotificationDispatcher(repoMock.Object);

            await Assert.ThrowsAsync<ArgumentException>(() => dispatcher.EnqueueAsync(new NotificationDispatchRequest
            {
                JobType = "ALERT",
                Channel = "PIGEON",
                Recipient = "rahul@example.in"
            }));

            repoMock.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task EnqueueFromTemplateAsync_RendersTokensAndQueuesOutboxJob()
        {
            var repoMock = new Mock<ICommunicationRepository>();
            repoMock.Setup(r => r.GetTemplateByCodeAsync("ATT_LOW_ATTENDANCE_ALERT", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NotificationTemplateDto
                {
                    TemplateId = 4,
                    TemplateCode = "ATT_LOW_ATTENDANCE_ALERT",
                    TemplateName = "Low Attendance Alert",
                    Channel = NotificationChannels.Sms,
                    BodyTemplate = "Alert: Attendance for {{StudentName}} in {{CourseCode}} is {{Percentage}}%.",
                    DltTemplateId = "DLT-TMPL-ATT-75",
                    IsActive = true
                });

            OutboxEnqueueDto? captured = null;
            repoMock.Setup(r => r.EnqueueOutboxJobAsync(It.IsAny<OutboxEnqueueDto>(), It.IsAny<CancellationToken>()))
                .Callback<OutboxEnqueueDto, CancellationToken>((dto, _) => captured = dto)
                .ReturnsAsync(99);

            var dispatcher = new NotificationDispatcher(repoMock.Object);
            var jobId = await dispatcher.EnqueueFromTemplateAsync(new EnqueueTemplatedNotificationRequest
            {
                TemplateCode = "att_low_attendance_alert",
                Recipient = "+919830011223",
                Tokens = new Dictionary<string, string>
                {
                    ["StudentName"] = "Priya Sen",
                    ["CourseCode"] = "CS101",
                    ["Percentage"] = "68.5"
                },
                CorrelationId = "corr-att-01"
            });

            Assert.Equal(99, jobId);
            Assert.NotNull(captured);
            Assert.Equal("SMS", captured.Channel);
            Assert.Equal("ATT_LOW_ATTENDANCE_ALERT", captured.JobType);
            Assert.Contains("Priya Sen", captured.PayloadJson);
            Assert.Contains("CS101", captured.PayloadJson);
            Assert.Contains("DLT-TMPL-ATT-75", captured.PayloadJson);
        }

        [Fact]
        public async Task EnqueueFromTemplateAsync_ThrowsKeyNotFoundWhenTemplateMissing()
        {
            var repoMock = new Mock<ICommunicationRepository>();
            repoMock.Setup(r => r.GetTemplateByCodeAsync("UNKNOWN_CODE", It.IsAny<CancellationToken>()))
                .ReturnsAsync((NotificationTemplateDto?)null);

            var dispatcher = new NotificationDispatcher(repoMock.Object);

            await Assert.ThrowsAsync<KeyNotFoundException>(() => dispatcher.EnqueueFromTemplateAsync(
                new EnqueueTemplatedNotificationRequest
                {
                    TemplateCode = "UNKNOWN_CODE",
                    Recipient = "student@vitmkolkata.edu.in"
                }));
        }
    }
}
