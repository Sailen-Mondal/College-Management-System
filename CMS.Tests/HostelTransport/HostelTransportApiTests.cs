// Author: Anushka
// Date: 2026-12-03
// Purpose: WebApplicationFactory integration tests verifying HostelTransportController RBAC, student self-view, and 409 capacity conflicts.

using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CMS.Business.Common;
using CMS.DataAccess.HostelTransport;
using CMS.Models.Common;
using CMS.Models.HostelTransport;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.HostelTransport
{
    public sealed class HostelTransportApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private readonly WebApplicationFactory<Program> _baseFactory;

        public HostelTransportApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task Student_CanReadOwnAllocations_ButGets403OnAllocateBed()
        {
            var repo = new Mock<IHostelTransportRepository>();
            repo.Setup(r => r.ListHostelAllocationsAsync(null, null, 1001L, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new HostelAllocationDto { AllocationId = 1, StudentId = 1001, HostelCode = "HST-VBH", RoomNumber = "101" } });

            using var factory = CreateFactory(repo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 1001));

            var okResp = await client.GetAsync("/api/v1/hostel-transport/hostel-allocations");
            Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);

            var denyResp = await client.PostAsJsonAsync("/api/v1/hostel-transport/hostel-allocations", new AllocateHostelBedRequest
            {
                RoomId = 1,
                AcademicYearId = 1,
                StudentId = 1001,
                EnrolmentNo = "VITM26CSE001",
                StudentName = "Rahul Sharma"
            });
            Assert.Equal(HttpStatusCode.Forbidden, denyResp.StatusCode);
        }

        [Fact]
        public async Task Warden_FullRoomAllocation_Returns409Conflict()
        {
            var repo = new Mock<IHostelTransportRepository>();
            repo.Setup(r => r.AllocateHostelBedAsync(It.IsAny<AllocateHostelBedRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HostelAllocationResultDto { ResultCode = -2, ResultMessage = "Selected hostel room has no remaining bed capacity." });

            using var factory = CreateFactory(repo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.WARDEN));

            var resp = await client.PostAsJsonAsync("/api/v1/hostel-transport/hostel-allocations", new AllocateHostelBedRequest
            {
                RoomId = 1,
                AcademicYearId = 1,
                StudentId = 1009,
                EnrolmentNo = "VITM26CSE009",
                StudentName = "Test Resident"
            });
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        }

        [Fact]
        public async Task Warden_InvalidRoomOrRoutePayload_Returns400BadRequest()
        {
            var repo = new Mock<IHostelTransportRepository>();
            using var factory = CreateFactory(repo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.WARDEN));

            var invalidRoomResp = await client.PostAsJsonAsync("/api/v1/hostel-transport/hostel-rooms", new UpsertHostelRoomRequest
            {
                HostelId = 0,
                RoomNumber = "",
                BedCapacity = 0
            });
            Assert.Equal(HttpStatusCode.BadRequest, invalidRoomResp.StatusCode);

            var invalidRouteResp = await client.PostAsJsonAsync("/api/v1/hostel-transport/routes", new UpsertTransportRouteRequest
            {
                RouteCode = "",
                RouteName = "",
                StartPoint = ""
            });
            Assert.Equal(HttpStatusCode.BadRequest, invalidRouteResp.StatusCode);
        }

        private WebApplicationFactory<Program> CreateFactory(IHostelTransportRepository repo)
        {
            var auditMock = new Mock<IAuditService>();
            auditMock.Setup(a => a.WriteAsync(It.IsAny<AuditLogWriteRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var notifyMock = new Mock<INotificationDispatcher>();
            notifyMock.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(1L);

            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IHostelTransportRepository>();
                    services.AddScoped(_ => repo);
                    services.RemoveAll<IAuditService>();
                    services.AddScoped(_ => auditMock.Object);
                    services.RemoveAll<INotificationDispatcher>();
                    services.AddScoped(_ => notifyMock.Object);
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

        private static string CreateJwt(string role, long? studentId = null)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "701"),
                new Claim(ClaimTypes.Name, $"test.{role.ToLowerInvariant()}"),
                new Claim(ClaimTypes.Role, role)
            };

            if (studentId.HasValue)
            {
                claims.Add(new Claim("cms_student_id", studentId.Value.ToString(CultureInfo.InvariantCulture)));
            }

            var token = new JwtSecurityToken("CMS.Api", "CMS.Web", claims, expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
