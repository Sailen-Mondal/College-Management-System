// Author: Anushka
// Date: 2026-12-03
// Purpose: WebApplicationFactory integration tests verifying LibraryController RBAC, OPAC search, 409 conflicts, and Excel export.

using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Library;
using CMS.Models.Common;
using CMS.Models.Library;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Library
{
    public sealed class LibraryApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public LibraryApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task OpacSearch_AuthenticatedStudent_Allowed_WhileIssueDeniedWith403()
        {
            var repo = new Mock<ILibraryRepository>();
            repo.Setup(r => r.ListBooksAsync(null, null, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new BookCatalogDto { BookId = 1, ISBN13 = "9780198099307", Title = "Data Structures Using C", Authors = "Reema Thareja", TotalCopies = 2, AvailableCopies = 1 }
                });

            using var factory = CreateFactory(repo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 1001));

            var opacResp = await client.GetAsync("/api/v1/library/books");
            Assert.Equal(HttpStatusCode.OK, opacResp.StatusCode);

            var issueResp = await client.PostAsJsonAsync("/api/v1/library/loans/issue", new IssueBookRequest { MemberId = 1, Barcode = "LIB-BC-1002" });
            Assert.Equal(HttpStatusCode.Forbidden, issueResp.StatusCode);
        }

        [Fact]
        public async Task IssueLoan_ConflictAndCatalogueExport_WorkEndToEnd()
        {
            var repo = new Mock<ILibraryRepository>();
            repo.Setup(r => r.IssueLoanAsync(It.IsAny<IssueBookRequest>(), It.IsAny<long?>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new IssueBookResultDto { ResultCode = -2, ResultMessage = "Book copy is already Issued." });
            repo.Setup(r => r.ListBooksAsync(null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new BookCatalogDto { BookId = 1, ISBN13 = "9780198099307", Title = "Data Structures Using C", Authors = "Reema Thareja" } });

            using var factory = CreateFactory(repo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.LIBRARIAN));

            var issueResp = await client.PostAsJsonAsync("/api/v1/library/loans/issue", new IssueBookRequest { MemberId = 1, Barcode = "LIB-BC-1001" });
            Assert.Equal(HttpStatusCode.Conflict, issueResp.StatusCode);

            var exportResp = await client.GetAsync("/api/v1/library/books/export");
            var bytes = await exportResp.Content.ReadAsByteArrayAsync();
            Assert.Equal(HttpStatusCode.OK, exportResp.StatusCode);
            Assert.Equal((byte)'P', bytes[0]);
            Assert.Equal((byte)'K', bytes[1]);
        }

        private WebApplicationFactory<Program> CreateFactory(ILibraryRepository libRepo)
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
                    services.RemoveAll<ILibraryRepository>();
                    services.AddScoped(_ => libRepo);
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
                new Claim(ClaimTypes.NameIdentifier, "601"),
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
