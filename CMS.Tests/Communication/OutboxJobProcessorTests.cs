// Author: Anushka
// Date: 2026-12-02
// Purpose: Unit tests for OutboxJobProcessor channel routing, coordinator retry handling, and worker integration.

using CMS.Business.Communication;
using CMS.DataAccess.Communication;
using CMS.DataAccess.Core;
using CMS.Worker.Workers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.Communication
{
    public sealed class OutboxJobProcessorTests
    {
        [Fact]
        public async Task ProcessJobAsync_RoutesSmsPayloadToSmsSenderWithDltId()
        {
            var emailMock = new Mock<IEmailChannelSender>(MockBehavior.Strict);
            var smsMock = new Mock<ISmsChannelSender>();
            var processor = new OutboxJobProcessor(emailMock.Object, smsMock.Object);

            var job = new OutboxJobDto
            {
                OutboxJobId = 15,
                JobType = "AUTH_2FA_OTP",
                Channel = "SMS",
                Recipient = "+919830099887",
                PayloadJson = "{\"body\":\"VITM CMS login OTP is 482910.\",\"dltTemplateId\":\"DLT-TMPL-AUTH-2FA\"}",
                CorrelationId = "corr-2fa"
            };

            await processor.ProcessJobAsync(job);

            smsMock.Verify(s => s.SendAsync(
                15,
                "+919830099887",
                "VITM CMS login OTP is 482910.",
                "AUTH_2FA_OTP",
                "DLT-TMPL-AUTH-2FA",
                "corr-2fa",
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DrainBatchAsync_MarksSucceededAndFailedJobsAppropriately()
        {
            var outboxRepo = new Mock<IOutboxRepository>();
            outboxRepo.Setup(r => r.ClaimBatchAsync(20, "worker-a", 120, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new OutboxJobDto { OutboxJobId = 1, JobType = "T1", Channel = "EMAIL", Recipient = "a@b.in", PayloadJson = "{\"body\":\"ok\"}", AttemptCount = 1 },
                    new OutboxJobDto { OutboxJobId = 2, JobType = "T2", Channel = "EMAIL", Recipient = "fail@b.in", PayloadJson = "{\"body\":\"boom\"}", AttemptCount = 2 }
                });
            outboxRepo.Setup(r => r.MarkCompleteAsync(1, "worker-a", It.IsAny<CancellationToken>())).ReturnsAsync(1);
            outboxRepo.Setup(r => r.MarkFailedAsync(2, It.IsAny<string>(), 120, "worker-a", It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var processorMock = new Mock<IOutboxJobProcessor>();
            processorMock.Setup(p => p.ProcessJobAsync(It.Is<OutboxJobDto>(j => j.OutboxJobId == 1), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            processorMock.Setup(p => p.ProcessJobAsync(It.Is<OutboxJobDto>(j => j.OutboxJobId == 2), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("SMTP relay timeout"));

            var coordinator = new OutboxDrainCoordinator(outboxRepo.Object, processorMock.Object);
            var result = await coordinator.DrainBatchAsync(20, "worker-a", 120);

            Assert.Equal(2, result.ClaimedCount);
            Assert.Equal(1, result.SucceededCount);
            Assert.Equal(1, result.FailedCount);
            outboxRepo.Verify(r => r.MarkCompleteAsync(1, "worker-a", It.IsAny<CancellationToken>()), Times.Once);
            outboxRepo.Verify(r => r.MarkFailedAsync(2, "SMTP relay timeout", 120, "worker-a", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task OutboxDrainWorker_InvokesInjectedJobProcessorBeforeMarkingComplete()
        {
            var outboxRepo = new Mock<IOutboxRepository>();
            outboxRepo.Setup(r => r.ClaimBatchAsync(20, "worker-x", 120, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new OutboxJobDto { OutboxJobId = 77, JobType = "NOTICE", Channel = "INAPP", Recipient = "all", PayloadJson = "{}" }
                });
            outboxRepo.Setup(r => r.MarkCompleteAsync(77, "worker-x", It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var processorMock = new Mock<IOutboxJobProcessor>();
            var monitorMock = new Mock<IOptionsMonitor<OutboxOptions>>();
            monitorMock.SetupGet(m => m.CurrentValue).Returns(new OutboxOptions
            {
                RunEmbeddedInApi = false,
                BatchSize = 20,
                LockDurationSeconds = 120,
                WorkerId = "worker-x"
            });

            var worker = new OutboxDrainWorker(
                outboxRepo.Object,
                monitorMock.Object,
                Options.Create(new DatabaseOptions { DefaultConnection = "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;" }),
                NullLogger<OutboxDrainWorker>.Instance,
                processorMock.Object);

            var processed = await worker.DrainOnceAsync(CancellationToken.None);

            Assert.Equal(1, processed);
            processorMock.Verify(p => p.ProcessJobAsync(It.Is<OutboxJobDto>(j => j.OutboxJobId == 77), It.IsAny<CancellationToken>()), Times.Once);
            outboxRepo.Verify(r => r.MarkCompleteAsync(77, "worker-x", It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
