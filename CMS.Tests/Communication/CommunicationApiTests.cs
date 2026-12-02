// Author: Anushka
// Date: 2026-12-02
// Purpose: WebApplicationFactory API integration tests for CommunicationController RBAC, outbox enqueue, drain, and SMS sandbox.

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CMS.Business.Communication;
using CMS.DataAccess.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Communication
{
    public sealed class CommunicationApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Comm_Integration_Test_Signing_Key_Min_32_Bytes";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public CommunicationApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task ListTemplates_AsFaculty_Returns403Forbidden()
        {
            var commRepo = new Mock<ICommunicationRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(commRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY));

            var response = await client.GetAsync("/api/v1/communication/templates");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task EnqueueTemplated_AsSuperAdmin_ReturnsQueuedJobId()
        {
            var commRepo = new Mock<ICommunicationRepository>();
            commRepo.Setup(r => r.GetTemplateByCodeAsync("AUTH_2FA_OTP", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NotificationTemplateDto
                {
                    TemplateId = 2,
                    TemplateCode = "AUTH_2FA_OTP",
                    TemplateName = "2FA OTP",
                    Channel = NotificationChannels.Sms,
                    BodyTemplate = "OTP is {{OtpCode}}",
                    DltTemplateId = "DLT-2FA",
                    IsActive = true
                });
            commRepo.Setup(r => r.EnqueueOutboxJobAsync(It.IsAny<OutboxEnqueueDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(501);

            using var factory = CreateFactory(commRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.SUPER_ADMIN));

            var response = await client.PostAsJsonAsync("/api/v1/communication/outbox/enqueue-templated", new EnqueueTemplatedNotificationRequest
            {
                TemplateCode = "AUTH_2FA_OTP",
                Recipient = "+919830011223",
                Tokens = new Dictionary<string, string> { ["OtpCode"] = "123456" }
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<long>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.Equal(501, envelope.Data);
        }

        [Fact]
        public async Task DrainOutbox_AsRegistrar_ReturnsDrainSummary()
        {
            var commRepo = new Mock<ICommunicationRepository>();
            var drainMock = new Mock<IOutboxDrainCoordinator>();
            drainMock.Setup(d => d.DrainBatchAsync(20, It.IsAny<string>(), 120, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new OutboxDrainResultDto
                {
                    ClaimedCount = 3,
                    SucceededCount = 3,
                    FailedCount = 0,
                    WorkerId = "cms-api-ondemand"
                });

            using var factory = CreateFactory(commRepo.Object, drainMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.REGISTRAR));

            var response = await client.PostAsync("/api/v1/communication/outbox/drain?batchSize=20", null);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<OutboxDrainResultDto>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.NotNull(envelope.Data);
            Assert.Equal(3, envelope.Data.SucceededCount);
        }

        private WebApplicationFactory<Program> CreateFactory(
            ICommunicationRepository commRepository,
            IOutboxDrainCoordinator? drainCoordinator = null)
        {
            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<ICommunicationRepository>();
                    services.AddSingleton(_ => commRepository);

                    if (drainCoordinator != null)
                    {
                        services.RemoveAll<IOutboxDrainCoordinator>();
                        services.AddSingleton(_ => drainCoordinator);
                    }

                    services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                    {
                        options.TokenValidationParameters = new TokenValidationParameters
                        {
                            ValidateIssuer = true,
                            ValidateAudience = true,
                            ValidateLifetime = true,
                            ValidateIssuerSigningKey = true,
                            ValidIssuer = "CMS.Api",
                            ValidAudience = "CMS.Web",
                            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey)),
                            ClockSkew = TimeSpan.FromSeconds(15)
                        };
                    });
                });
            });
        }

        private static string CreateJwt(string role)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "202"),
                new Claim(ClaimTypes.Name, "anushka.admin"),
                new Claim(ClaimTypes.Role, role)
            };

            var token = new JwtSecurityToken(
                issuer: "CMS.Api",
                audience: "CMS.Web",
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
