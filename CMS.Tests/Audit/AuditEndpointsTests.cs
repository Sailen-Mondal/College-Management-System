// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: WebApplicationFactory contract tests for AuditLogsController RBAC, query validation, and responses.

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CMS.Business.Auth;
using CMS.DataAccess.Audit;
using CMS.Models.Audit;
using CMS.Models.Common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.Audit
{
    public sealed class AuditEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public AuditEndpointsTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task SearchAuditLogs_EnforcesAuthAndAuditViewerPolicy()
        {
            var repoMock = new Mock<IAuditRepository>();
            repoMock.Setup(r => r.SearchAsync(It.IsAny<AuditLogSearchRequestDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<AuditLogEntryDto>
                {
                    Items = new List<AuditLogEntryDto>
                    {
                        new AuditLogEntryDto
                        {
                            AuditLogId = 1001,
                            ModuleCode = "AUTH",
                            EntityName = "auth.Users",
                            EntityId = "1",
                            Action = "LOGIN_SUCCESS",
                            UserName = "admin.rahul",
                            CreatedAtUtc = DateTimeOffset.UtcNow
                        }
                    },
                    TotalCount = 1,
                    PageNumber = 1,
                    PageSize = 25
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();

            var unauth = await client.GetAsync("/api/v1/audit/logs");
            Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY));
            var forbidden = await client.GetAsync("/api/v1/audit/logs");
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.REGISTRAR));
            var ok = await client.GetAsync("/api/v1/audit/logs?moduleCode=auth");
            Assert.Equal(HttpStatusCode.OK, ok.StatusCode);

            var envelope = await ok.Content.ReadFromJsonAsync<ApiEnvelope<PagedResult<AuditLogEntryDto>>>(JsonOptions);
            Assert.NotNull(envelope?.Data);
            Assert.True(envelope.Success);
            Assert.Single(envelope.Data.Items);
            Assert.Equal("LOGIN_SUCCESS", envelope.Data.Items[0].Action);
        }

        [Fact]
        public async Task SearchAuditLogs_InvalidDateRange_Returns400()
        {
            var repoMock = new Mock<IAuditRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                CreateJwt(SecurityConstants.FACULTY, "RPT.AUDIT.VIEW"));

            var response = await client.GetAsync("/api/v1/audit/logs?fromUtc=2026-12-10T00:00:00Z&toUtc=2026-12-01T00:00:00Z");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        private WebApplicationFactory<Program> CreateFactory(IAuditRepository auditRepository)
        {
            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IAuditRepository>();
                    services.AddScoped(_ => auditRepository);
                });
            });
        }

        private static string CreateJwt(string role, params string[] permissions)
        {
            var jwtService = new JwtTokenService(Options.Create(new JwtOptions
            {
                Issuer = "CMS.Api",
                Audience = "CMS.Web",
                SigningKey = JwtOptions.NonProdFallbackSigningKey,
                AccessTokenMinutes = 20
            }));

            return jwtService.GenerateAccessToken(new JwtTokenUserDescriptor
            {
                UserId = 1,
                Username = "test.user",
                Email = "test@vitmkolkata.edu.in",
                FullName = "Test User",
                SessionId = "sid-audit-test",
                RoleCodes = new[] { role },
                PermissionCodes = permissions
            }).Token;
        }
    }
}
