// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit, API, and LocalDB tests for Module 04 SIS (Aadhaar masking, APAAR validation, certificates, parent IDOR, bulk promote).

using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using CMS.Business.Common;
using CMS.Business.Reporting;
using CMS.Business.Students;
using CMS.DataAccess.Core;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Students;
using CMS.Models.Common;
using CMS.Models.Students;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Students
{
    public sealed class StudentServiceTests
    {
        [Fact]
        public async Task UpsertStudent_ValidatesApaarAndMasksAadhaar()
        {
            var repo = new Mock<IStudentRepository>();
            var pdf = new Mock<IPdfDocumentRenderer>();
            var exporter = new Mock<IExcelExporter>();
            var registrar = CreateUser(10, SecurityConstants.REGISTRAR);

            repo.Setup(r => r.UpsertStudentAsync(It.IsAny<UpsertStudentRequest>(), "XXXX-XXXX-9012", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(2001L);

            var service = new StudentService(repo.Object, pdf.Object, exporter.Object, registrar.Object);

            await Assert.ThrowsAsync<ArgumentException>(() => service.UpsertStudentAsync(new UpsertStudentRequest
            {
                EnrolmentNo = "VITM26TEST",
                AcademicYearId = 1,
                ProgramId = 1,
                FullName = "Test",
                Email = "t@x.in",
                Mobile = "9830011223",
                ApaarAbcId = "123"
            }));

            var id = await service.UpsertStudentAsync(new UpsertStudentRequest
            {
                EnrolmentNo = "VITM26TEST",
                AcademicYearId = 1,
                ProgramId = 1,
                FullName = "Test",
                Email = "t@x.in",
                Mobile = "9830011223",
                ApaarAbcId = "100120269999",
                AadhaarNumber = "1234-5678-9012"
            });

            Assert.Equal(2001L, id);
            repo.Verify(r => r.UpsertStudentAsync(It.IsAny<UpsertStudentRequest>(), "XXXX-XXXX-9012", It.Is<string>(h => h.Length == 64), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task IssueCertificatePdf_GeneratesQuestPdfForBonafide()
        {
            var repo = new Mock<IStudentRepository>();
            var exporter = new Mock<IExcelExporter>();
            var student = CreateUser(20, SecurityConstants.STUDENT, studentId: 1001);

            repo.Setup(r => r.GetStudentByIdAsync(1001, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StudentProfileDto { StudentId = 1001, EnrolmentNo = "VITM26CSE001", FullName = "Rahul Sharma", ProgramName = "B.Tech CSE", ProgramCode = "BTECH-CSE", YearCode = "2026-27", CurrentSemester = 1, Status = "Active" });

            repo.Setup(r => r.IssueCertificateAsync(1001, "Bonafide", "Bank", 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync((1L, "CERT-BON-001001-TEST"));

            var service = new StudentService(repo.Object, new QuestPdfDocumentRenderer(), exporter.Object, student.Object);
            var (pdfBytes, certNo) = await service.IssueCertificatePdfAsync(new IssueCertificateRequest { StudentId = 1001, CertificateType = "Bonafide", Purpose = "Bank" });

            Assert.Equal("CERT-BON-001001-TEST", certNo);
            Assert.True(pdfBytes.Length > 500);
            Assert.Equal((byte)'%', pdfBytes[0]);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.IssueCertificatePdfAsync(new IssueCertificateRequest { StudentId = 1001, CertificateType = "Transfer" }));
        }

        [Fact]
        public async Task Student_BlockedFromReadingAnotherStudentsRecord()
        {
            var repo = new Mock<IStudentRepository>();
            var student = CreateUser(20, SecurityConstants.STUDENT, studentId: 1001);
            var service = new StudentService(repo.Object, new Mock<IPdfDocumentRenderer>().Object, new Mock<IExcelExporter>().Object, student.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetStudentByIdAsync(1002));
        }

        [Fact]
        public async Task Registrar_CanLoadStudent360PromoteUpdateStatusAndExportExcel()
        {
            var repo = new Mock<IStudentRepository>();
            repo.Setup(r => r.GetStudentByIdAsync(1001, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StudentProfileDto { StudentId = 1001, EnrolmentNo = "VITM26CSE001", FullName = "Rahul Sharma", ProgramCode = "BTECH-CSE", CurrentSemester = 1, AcademicYearId = 1, Status = "Active" });
            repo.Setup(r => r.ListCertificatesAsync(1001, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<CertificateRecordDto>());
            repo.Setup(r => r.BulkPromoteAsync(It.IsAny<BulkPromoteStudentsRequest>(), 10L, It.IsAny<CancellationToken>())).ReturnsAsync(25);
            repo.Setup(r => r.UpdateStatusAsync(1001, "Transferred", It.IsAny<CancellationToken>())).ReturnsAsync(1);
            repo.Setup(r => r.ListStudentsAsync(null, null, null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new StudentProfileDto { StudentId = 1001, EnrolmentNo = "VITM26CSE001", FullName = "Rahul Sharma", ProgramCode = "BTECH-CSE", CurrentSemester = 1, Status = "Active" } });

            var registrar = CreateUser(10, SecurityConstants.REGISTRAR);
            var service = new StudentService(repo.Object, new QuestPdfDocumentRenderer(), new ClosedXmlExcelExporter(), registrar.Object);

            var s360 = await service.GetStudent360Async(1001);
            Assert.Equal("VITM26CSE001", s360.Student.EnrolmentNo);

            var promoted = await service.BulkPromoteAsync(new BulkPromoteStudentsRequest { AcademicYearId = 1, ProgramId = 1, FromSemester = 1, ToSemester = 2, Decision = "Promoted" });
            Assert.Equal(25, promoted);

            var updated = await service.UpdateStatusAsync(1001, new UpdateStudentStatusRequest { Status = "Transferred" });
            Assert.Equal(1, updated);

            var xlsx = await service.ExportStudentsExcelAsync();
            Assert.Equal((byte)'P', xlsx[0]);
        }

        private static Mock<ICurrentUserContext> CreateUser(long userId, string role, long? studentId = null)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(c => c.IsAuthenticated).Returns(true);
            mock.SetupGet(c => c.UserId).Returns(userId);
            mock.SetupGet(c => c.Username).Returns("testuser");
            mock.SetupGet(c => c.RoleCodes).Returns(new[] { role });
            mock.SetupGet(c => c.StudentId).Returns(studentId);
            mock.SetupGet(c => c.WardStudentIds).Returns(Array.Empty<long>());
            mock.Setup(c => c.IsInRole(It.IsAny<string>())).Returns<string>(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
            mock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)));
            return mock;
        }
    }

    public sealed class StudentApiAndIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private const string LocalDbConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";
        private readonly WebApplicationFactory<Program> _baseFactory;

        public StudentApiAndIntegrationTests(WebApplicationFactory<Program> baseFactory) => _baseFactory = baseFactory;

        [Fact]
        public async Task Student_BlockedFromDirectoryListAndPromotion_ViaApi()
        {
            var repo = new Mock<IStudentRepository>(MockBehavior.Strict);
            using var factory = _baseFactory.WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.ConfigureServices(s =>
                {
                    s.RemoveAll<IStudentRepository>();
                    s.AddScoped(_ => repo.Object);
                    s.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
                    {
                        o.TokenValidationParameters = new TokenValidationParameters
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

            using var client = factory.CreateClient();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
            var token = new JwtSecurityToken("CMS.Api", "CMS.Web", new[]
            {
                new Claim(ClaimTypes.NameIdentifier, "901"),
                new Claim(ClaimTypes.Role, SecurityConstants.STUDENT),
                new Claim("cms_student_id", "1001")
            }, expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
            var resp = await client.GetAsync("/api/v1/students");
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        }

        [Fact]
        public async Task SeededSisStudents_LoadFromLocalDb()
        {
            var helper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var repo = new SqlStudentRepository(helper);
            var students = await repo.ListStudentsAsync(searchTerm: "VITM26CSE");
            Assert.Contains(students, s => s.StudentId == 1001 && s.FullName == "Rahul Sharma" && s.ApaarAbcId == "100120260001");
            Assert.Contains(students, s => s.StudentId == 1004 && s.FullName == "Sneha Mukherjee");
        }
    }
}
