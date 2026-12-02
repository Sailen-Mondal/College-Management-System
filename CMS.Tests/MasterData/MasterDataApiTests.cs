// Author: Anushka
// Date: 2026-12-02
// Purpose: WebApplicationFactory integration tests verifying MasterDataController RBAC, validation, and responses.

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CMS.DataAccess.MasterData;
using CMS.Models.Common;
using CMS.Models.MasterData;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.MasterData
{
    public sealed class MasterDataApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public MasterDataApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task GetDepartments_Unauthenticated_Returns401()
        {
            using var client = _baseFactory.CreateClient();
            var response = await client.GetAsync("/api/v1/master-data/departments");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetDepartments_Authenticated_ReturnsApiEnvelope()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.ListDepartmentsAsync(null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new DepartmentDto { DepartmentId = 1, DepartmentCode = "CSE", DepartmentName = "Computer Science and Engineering", IsAcademic = true, IsActive = true }
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY));

            var response = await client.GetAsync("/api/v1/master-data/departments");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<List<DepartmentDto>>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.NotNull(envelope.Data);
            Assert.Single(envelope.Data);
            Assert.Equal("CSE", envelope.Data[0].DepartmentCode);
        }

        [Fact]
        public async Task UpsertDepartment_AsStudentRole_Returns403Forbidden()
        {
            var repoMock = new Mock<IMasterDataRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT));

            var response = await client.PostAsJsonAsync("/api/v1/master-data/departments", new UpsertDepartmentRequest
            {
                DepartmentCode = "IT",
                DepartmentName = "Information Technology"
            });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task TransitionAcademicYearState_IllegalSkip_Returns409Conflict()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.ListAcademicYearsAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AcademicYearDto { AcademicYearId = 1, YearCode = "2026-27", LifecycleState = AcademicYearLifecycleStates.Draft }
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.REGISTRAR));

            using var req = new HttpRequestMessage(HttpMethod.Patch, "/api/v1/master-data/academic-years/1/state")
            {
                Content = JsonContent.Create(new UpdateAcademicYearStateRequest
                {
                    LifecycleState = AcademicYearLifecycleStates.Archived
                })
            };

            var response = await client.SendAsync(req);

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<int>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.Equal(409, envelope.Error?.Status);
        }

        [Fact]
        public async Task ExportDepartments_ReturnsValidExcelWorkbook()
        {
            var repoMock = new Mock<IMasterDataRepository>();
            repoMock.Setup(r => r.ListDepartmentsAsync(null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new DepartmentDto { DepartmentId = 1, DepartmentCode = "CSE", DepartmentName = "Computer Science", IsAcademic = true, IsActive = true }
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.REGISTRAR));

            var response = await client.GetAsync("/api/v1/master-data/export/departments");
            var bytes = await response.Content.ReadAsByteArrayAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(bytes.Length > 100);
            Assert.Equal((byte)'P', bytes[0]);
            Assert.Equal((byte)'K', bytes[1]);
        }

        private WebApplicationFactory<Program> CreateFactory(IMasterDataRepository repository)
        {
            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IMasterDataRepository>();
                    services.AddScoped(_ => repository);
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
                new Claim(ClaimTypes.NameIdentifier, "101"),
                new Claim(ClaimTypes.Name, "anushka.registrar"),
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
