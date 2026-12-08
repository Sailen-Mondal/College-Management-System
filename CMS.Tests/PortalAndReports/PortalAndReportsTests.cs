// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit, API, and LocalDB tests for Module 13 Portal & Module 14 MIS/NAAC/DPDP (multi-ward IDOR, KPI summary, NAAC export, Two-Tier PII Erasure).

using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using CMS.Business.Attendance;
using CMS.Business.Common;
using CMS.Business.Portal;
using CMS.Business.Reporting;
using CMS.Business.Reports;
using CMS.DataAccess.Communication;
using CMS.DataAccess.Core;
using CMS.DataAccess.Exams;
using CMS.DataAccess.Fees;
using CMS.DataAccess.Library;
using CMS.DataAccess.Portal;
using CMS.DataAccess.Reports;
using CMS.DataAccess.Students;
using CMS.DataAccess.Timetable;
using CMS.Models.Common;
using CMS.Models.Portal;
using CMS.Models.Reports;
using CMS.Models.Students;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.PortalAndReports
{
    public sealed class PortalAndReportsUnitTests
    {
        [Fact]
        public async Task PortalDashboard_EnforcesParentMultiWardIdorAndReturnsAggregatedData()
        {
            var portalRepo = new Mock<IPortalRepository>();
            var stuRepo = new Mock<IStudentRepository>();
            stuRepo.Setup(s => s.ListParentWardsAsync(77, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ParentWardDto { ParentUserId = 77, StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma" } });
            stuRepo.Setup(s => s.GetStudentByIdAsync(1001, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StudentProfileDto { StudentId = 1001, AcademicYearId = 1, CurrentSemester = 1, EnrolmentNo = "VITM26CSE001", FullName = "Rahul Sharma" });

            var parentMock = new Mock<ICurrentUserContext>();
            parentMock.SetupGet(c => c.IsAuthenticated).Returns(true);
            parentMock.SetupGet(c => c.UserId).Returns(77L);
            parentMock.SetupGet(c => c.WardStudentIds).Returns(Array.Empty<long>());
            parentMock.Setup(c => c.IsInRole(SecurityConstants.PARENT)).Returns(true);
            parentMock.Setup(c => c.IsInRole(It.Is<string>(r => r != SecurityConstants.PARENT))).Returns(false);
            parentMock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Contains(SecurityConstants.PARENT));

            var service = new PortalService(
                portalRepo.Object,
                stuRepo.Object,
                new Mock<ITimetableRepository>().Object,
                new Mock<IAttendanceEligibilityReader>().Object,
                new Mock<IExamRepository>().Object,
                new Mock<IFeeRepository>().Object,
                new Mock<ILibraryRepository>().Object,
                new Mock<INoticeRepository>().Object,
                parentMock.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetDashboardAsync(1002));
            var okDash = await service.GetDashboardAsync();
            Assert.Equal("VITM26CSE001", okDash.Student.EnrolmentNo);

            portalRepo.Setup(p => p.CreateProfileRequestAsync(1001, 77L, It.IsAny<SubmitProfileUpdateRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(15L);
            portalRepo.Setup(p => p.ListProfileRequestsAsync(1001, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ProfileUpdateRequestDto { RequestId = 15L, StudentId = 1001, Reason = "Phone changed", Status = "Pending" } });
            var reqId = await service.SubmitProfileRequestAsync(new SubmitProfileUpdateRequest { StudentId = 1001, RequestedMobile = "+919830011229", Reason = "Phone changed" });
            Assert.Equal(15L, reqId);
            Assert.Single(await service.ListProfileRequestsAsync(1001));

            var regMock = new Mock<ICurrentUserContext>();
            regMock.SetupGet(c => c.IsAuthenticated).Returns(true);
            regMock.SetupGet(c => c.UserId).Returns(3L);
            regMock.SetupGet(c => c.WardStudentIds).Returns(Array.Empty<long>());
            regMock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns(true);
            portalRepo.Setup(p => p.ReviewProfileRequestAsync(15L, "Approved", 3L, "Verified", It.IsAny<CancellationToken>())).ReturnsAsync(1);
            var regService = new PortalService(
                portalRepo.Object,
                stuRepo.Object,
                new Mock<ITimetableRepository>().Object,
                new Mock<IAttendanceEligibilityReader>().Object,
                new Mock<IExamRepository>().Object,
                new Mock<IFeeRepository>().Object,
                new Mock<ILibraryRepository>().Object,
                new Mock<INoticeRepository>().Object,
                regMock.Object);
            Assert.Equal(1, await regService.ReviewProfileRequestAsync(15L, new ReviewProfileUpdateRequest { Status = "Approved", ReviewerRemarks = "Verified" }));
        }

        [Fact]
        public async Task MisAndDpdpService_ExportsValidNaacExcelAndPdf()
        {
            var repo = new Mock<IMisAndDpdpRepository>();
            repo.Setup(r => r.GetKpiSummaryAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExecutiveKpiSummaryDto { ActiveStudents = 7, ActiveFaculty = 5, TotalFeeCollectedInr = 95000m });
            repo.Setup(r => r.GetNaacProgramProfileAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new NaacProgramProfileDto { ProgramCode = "BTECH-CSE", ProgramName = "B.Tech CSE", DegreeLevel = "UG", DepartmentCode = "CSE", EnrolledStudents = 7 } });

            var adminMock = new Mock<ICurrentUserContext>();
            adminMock.SetupGet(c => c.IsAuthenticated).Returns(true);
            adminMock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns(true);

            var service = new MisAndDpdpService(repo.Object, new QuestPdfDocumentRenderer(), new ClosedXmlExcelExporter(), adminMock.Object);
            var xlsx = await service.ExportNaacExcelAsync();
            var pdf = await service.ExportNaacPdfAsync();

            Assert.Equal((byte)'P', xlsx[0]);
            Assert.Equal((byte)'K', xlsx[1]);
            Assert.Equal((byte)'%', pdf[0]);
        }
    }

    public sealed class PortalAndReportsIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private const string LocalDbConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";
        private readonly WebApplicationFactory<Program> _baseFactory;

        public PortalAndReportsIntegrationTests(WebApplicationFactory<Program> baseFactory) => _baseFactory = baseFactory;

        [Fact]
        public async Task Student_BlockedFromDpdpErasureEndpoint_Returns403Forbidden()
        {
            using var factory = _baseFactory.WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.ConfigureServices(s =>
                {
                    s.RemoveAll<IMisAndDpdpRepository>();
                    s.AddScoped(_ => new Mock<IMisAndDpdpRepository>(MockBehavior.Strict).Object);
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
                new Claim(ClaimTypes.NameIdentifier, "950"),
                new Claim(ClaimTypes.Role, SecurityConstants.STUDENT),
                new Claim("cms_student_id", "1001")
            }, expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
            var resp = await client.GetAsync("/api/v1/reports/dpdp/erasures");
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        }

        [Fact]
        public async Task LocalDb_MisKpisNaacAndTwoTierDpdpErasure_WorkEndToEnd()
        {
            var helper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var rptRepo = new SqlMisAndDpdpRepository(helper);
            var stuRepo = new SqlStudentRepository(helper);

            var kpis = await rptRepo.GetKpiSummaryAsync();
            Assert.True(kpis.ActiveStudents >= 7);

            var naac = await rptRepo.GetNaacProgramProfileAsync();
            Assert.Contains(naac, n => n.ProgramCode == "BTECH-CSE");

            var enrolRes = await stuRepo.CreateFromAdmissionAsync(new StudentEnrolmentContractRequest
            {
                ApplicationId = 999888,
                ApplicationNo = "IT-DPDP-999888",
                AcademicYearId = 1,
                ProgramId = 1,
                FullName = "Temp DPDP Subject",
                DateOfBirth = new DateTime(2007, 1, 1),
                Gender = "Male",
                AdmissionCategory = "General",
                Email = "temp.dpdp@example.in",
                Mobile = "+919800099988"
            });

            long? erasureId = null;
            try
            {
                erasureId = await rptRepo.ProcessErasureAsync(new ExecuteDpdpErasureRequest { StudentId = enrolRes.StudentId, Reason = "Integration test erasure" }, 1);
                Assert.True(erasureId > 0);
                var scrubbed = await stuRepo.GetStudentByIdAsync(enrolRes.StudentId);
                Assert.StartsWith("REDACTED-", scrubbed!.FullName);
            }
            finally
            {
                await using var conn = new SqlConnection(LocalDbConnectionString);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand(
                    @"DELETE FROM [audit].[DpdpErasureRequests] WHERE [ErasureRequestId] = @Eid;
                      DELETE FROM [sis].[Students] WHERE [StudentId] = @Sid;", conn);
                cmd.Parameters.AddWithValue("@Eid", (object?)erasureId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Sid", enrolRes.StudentId);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
