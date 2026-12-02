// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Integration tests verifying /health/live, /health/ready, and /api/v1/system/ping via WebApplicationFactory.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CMS.Api.Controllers;
using CMS.DataAccess.Core;
using CMS.Models.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;

namespace CMS.Tests.Api
{
    public sealed class SystemHealthEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _factory;

        public SystemHealthEndpointsTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task HealthLive_ReturnsHealthy200()
        {
            using var client = _factory.CreateClient();

            var response = await client.GetAsync("/health/live");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Healthy", body);
        }

        [Fact]
        public async Task SystemPing_ReturnsApiEnvelopeAndEchoesCorrelationId()
        {
            using var client = _factory.CreateClient();
            const string correlationId = "test-corr-id-987654";

            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/system/ping");
            request.Headers.Add(SecurityConstants.CorrelationIdHeader, correlationId);

            var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.TryGetValues(SecurityConstants.CorrelationIdHeader, out var headerValues));
            Assert.Contains(correlationId, headerValues);

            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<SystemPingResponse>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.Equal(correlationId, envelope.CorrelationId);
            Assert.NotNull(envelope.Data);
            Assert.Equal("CMS.Api", envelope.Data.Service);
            Assert.Equal("Ok", envelope.Data.Status);
        }

        [Fact]
        public async Task HealthReady_UsesSystemHealthRepositoryResult()
        {
            var healthRepoMock = new Mock<ISystemHealthRepository>();
            healthRepoMock
                .Setup(r => r.CheckHealthAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DatabaseHealthStatus
                {
                    IsHealthy = true,
                    DatabaseName = "CMS_Dev",
                    ServerTimeUtc = DateTime.UtcNow,
                    SqlProductVersion = "15.0"
                });

            using var customFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<ISystemHealthRepository>();
                    services.AddScoped(_ => healthRepoMock.Object);
                });
            });

            using var client = customFactory.CreateClient();
            var response = await client.GetAsync("/health/ready");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Healthy", body);
        }
    }
}
