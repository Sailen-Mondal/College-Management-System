// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Unit tests for OutboxDrainWorker embedded-mode gating and batch claim/complete flow.

using CMS.DataAccess.Communication;
using CMS.DataAccess.Core;
using CMS.Worker.Workers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.Worker
{
    public sealed class OutboxDrainWorkerTests
    {
        [Fact]
        public async Task DrainOnceAsync_SkipsRepositoryWhenRunEmbeddedInApiIsTrue()
        {
            var outboxMock = new Mock<IOutboxRepository>(MockBehavior.Strict);
            var worker = CreateWorker(
                outboxMock.Object,
                new OutboxOptions { RunEmbeddedInApi = true },
                "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;");

            var processed = await worker.DrainOnceAsync(CancellationToken.None);

            Assert.Equal(0, processed);
            outboxMock.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task DrainOnceAsync_ClaimsAndCompletesPendingJobs()
        {
            var outboxMock = new Mock<IOutboxRepository>();
            outboxMock
                .Setup(r => r.ClaimBatchAsync(20, "worker-1", 120, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new OutboxJobDto
                    {
                        OutboxJobId = 42,
                        JobType = "WELCOME_EMAIL",
                        Channel = "EMAIL",
                        Recipient = "rahul.sharma@example.in",
                        Subject = "Admission Confirmed",
                        PayloadJson = "{}"
                    }
                });

            outboxMock
                .Setup(r => r.MarkCompleteAsync(42, "worker-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var worker = CreateWorker(
                outboxMock.Object,
                new OutboxOptions
                {
                    RunEmbeddedInApi = false,
                    BatchSize = 20,
                    LockDurationSeconds = 120,
                    WorkerId = "worker-1"
                },
                "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;");

            var processed = await worker.DrainOnceAsync(CancellationToken.None);

            Assert.Equal(1, processed);
            outboxMock.Verify(r => r.MarkCompleteAsync(42, "worker-1", It.IsAny<CancellationToken>()), Times.Once);
        }

        private static OutboxDrainWorker CreateWorker(
            IOutboxRepository repository,
            OutboxOptions outboxOptions,
            string connectionString)
        {
            var monitorMock = new Mock<IOptionsMonitor<OutboxOptions>>();
            monitorMock.SetupGet(m => m.CurrentValue).Returns(outboxOptions);

            return new OutboxDrainWorker(
                repository,
                monitorMock.Object,
                Options.Create(new DatabaseOptions { DefaultConnection = connectionString }),
                NullLogger<OutboxDrainWorker>.Instance);
        }
    }
}
