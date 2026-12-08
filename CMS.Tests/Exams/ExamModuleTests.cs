// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit, API, and LocalDB tests for Module 08 Exams & Results (3-tier Hall Ticket gate, marks lock/moderation, CBCS SGPA, Excel import).

using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CMS.Business.Attendance;
using CMS.Business.Common;
using CMS.Business.Exams;
using CMS.Business.Reporting;
using CMS.DataAccess.Core;
using CMS.DataAccess.Exams;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Students;
using CMS.Models.Attendance;
using CMS.Models.Common;
using CMS.Models.Exams;
using CMS.Models.MasterData;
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

namespace CMS.Tests.Exams
{
    public sealed class ExamServiceTests
    {
        [Fact]
        public async Task EvaluateHallTicket_BlocksUnpaidFeesAndDetainedAttendanceUnlessOverridden()
        {
            var examRepo = new Mock<IExamRepository>();
            var mstRepo = new Mock<IMasterDataRepository>();
            var stuRepo = new Mock<IStudentRepository>();
            var attReader = new Mock<IAttendanceEligibilityReader>();
            var feeGateway = new Mock<IFeeDuesGateway>();

            examRepo.Setup(r => r.ListCyclesAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ExamCycleDto { ExamCycleId = 1, AcademicYearId = 1, SemesterNumber = 1, CycleCode = "DEC-2026-SEM1" } });

            stuRepo.Setup(r => r.GetStudentByIdAsync(1004, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StudentProfileDto { StudentId = 1004, EnrolmentNo = "VITM26CSE004", FullName = "Sneha Mukherjee" });

            attReader.Setup(a => a.GetExamEligibilitySummaryAsync(1, 1, null, 1004, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ExamAttendanceEligibilityDto { StudentId = 1004, OverallPercent = 50.00m, EligibilityStatus = "Detained" } });

            feeGateway.Setup(f => f.CheckStudentEligibilityAsync(1004, 1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FeeDuesEligibilityResult { StudentId = 1004, IsCleared = false, OutstandingAmountInr = 45000m });

            examRepo.Setup(r => r.SaveHallTicketAsync(1, 1004, "VITM26CSE004", "Sneha Mukherjee", 50.00m, "Detained", false, false, null, "BlockedBoth", It.IsAny<CancellationToken>()))
                .ReturnsAsync((1L, "HT-1-VITM26CSE004"));

            examRepo.Setup(r => r.ListHallTicketsAsync(1, 1004, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new HallTicketDto { HallTicketId = 1, ExamCycleId = 1, StudentId = 1004, EligibilityStatus = "BlockedBoth", HallTicketNo = "HT-1-VITM26CSE004" } });

            var controllerUser = CreateUser(1, SecurityConstants.PRINCIPAL);
            var service = new ExamService(examRepo.Object, mstRepo.Object, stuRepo.Object, attReader.Object, feeGateway.Object, new QuestPdfDocumentRenderer(), controllerUser.Object);

            var blocked = await service.EvaluateAndIssueHallTicketAsync(new EvaluateHallTicketRequest { ExamCycleId = 1, StudentId = 1004 });
            Assert.Equal("BlockedBoth", blocked.EligibilityStatus);

            examRepo.Setup(r => r.SaveHallTicketAsync(1, 1004, "VITM26CSE004", "Sneha Mukherjee", 50.00m, "Detained", false, true, "Medical Board Approval", "Issued", It.IsAny<CancellationToken>()))
                .ReturnsAsync((1L, "HT-1-VITM26CSE004"));

            await service.EvaluateAndIssueHallTicketAsync(new EvaluateHallTicketRequest { ExamCycleId = 1, StudentId = 1004, IsPrincipalOverride = true, OverrideReason = "Medical Board Approval" });
            examRepo.Verify(r => r.SaveHallTicketAsync(1, 1004, "VITM26CSE004", "Sneha Mukherjee", 50.00m, "Detained", false, true, "Medical Board Approval", "Issued", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ProcessCycleResults_ComputesCbcsSgpaAndBacklogs()
        {
            var examRepo = new Mock<IExamRepository>();
            var mstRepo = new Mock<IMasterDataRepository>();
            var stuRepo = new Mock<IStudentRepository>();

            examRepo.Setup(r => r.ListCyclesAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ExamCycleDto { ExamCycleId = 1, AcademicYearId = 1, SemesterNumber = 1, RegulationId = 1 } });

            mstRepo.Setup(m => m.ListGradingSchemeByRegulationAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<GradingSchemeEntryDto>());

            examRepo.Setup(r => r.ListMarksAsync(1, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new ExamMarkDto { ExamCycleId = 1, ExamTypeId = 4, WeightagePercent = 50m, CourseId = 1, CourseCode = "CS101", CourseTitle = "Programming", Credits = 4.0m, StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", MaxMarks = 100m, MarksObtained = 92m },
                    new ExamMarkDto { ExamCycleId = 1, ExamTypeId = 4, WeightagePercent = 50m, CourseId = 2, CourseCode = "MA101", CourseTitle = "Maths", Credits = 4.0m, StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", MaxMarks = 100m, MarksObtained = 82m }
                });

            StudentSemesterResultDto? captured = null;
            examRepo.Setup(r => r.SaveCourseAndSemesterResultAsync(It.IsAny<StudentSemesterResultDto>(), It.IsAny<StudentCourseResultDto>(), It.IsAny<CancellationToken>()))
                .Callback<StudentSemesterResultDto, StudentCourseResultDto, CancellationToken>((s, _, _) => captured = s)
                .Returns(Task.CompletedTask);

            var user = CreateUser(1, SecurityConstants.EXAM_CONTROLLER);
            var service = new ExamService(examRepo.Object, mstRepo.Object, stuRepo.Object, new Mock<IAttendanceEligibilityReader>().Object, new Mock<IFeeDuesGateway>().Object, new QuestPdfDocumentRenderer(), user.Object);

            var count = await service.ProcessCycleResultsAsync(1);
            Assert.Equal(1, count);
            Assert.NotNull(captured);
            Assert.Equal(9.50m, captured!.Sgpa);
            Assert.Equal("Pass", captured.ResultStatus);
        }

        [Fact]
        public async Task RenderHallTicketPdf_BlocksDetainedStudentUnlessPrincipalOverride()
        {
            var examRepo = new Mock<IExamRepository>();
            var mstRepo = new Mock<IMasterDataRepository>();
            var stuRepo = new Mock<IStudentRepository>();
            var attReader = new Mock<IAttendanceEligibilityReader>();
            var feeGateway = new Mock<IFeeDuesGateway>();

            examRepo.Setup(r => r.ListCyclesAsync(null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ExamCycleDto { ExamCycleId = 1, AcademicYearId = 1, SemesterNumber = 1, CycleCode = "DEC-2026-SEM1" } });
            examRepo.Setup(r => r.ListDateSheetAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<ExamDateSheetItemDto>());

            examRepo.Setup(r => r.ListHallTicketsAsync(1, 1004, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new HallTicketDto
                    {
                        HallTicketId = 1, ExamCycleId = 1, StudentId = 1004, EnrolmentNo = "VITM26CSE004",
                        StudentName = "Sneha Mukherjee", HallTicketNo = "HT-1-VITM26CSE004",
                        IsPrincipalOverride = false, EligibilityStatus = "Issued"
                    }
                });

            attReader.Setup(a => a.GetExamEligibilitySummaryAsync(1, 1, null, 1004, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new ExamAttendanceEligibilityDto { StudentId = 1004, OverallPercent = 50.00m, EligibilityStatus = "Detained" } });

            var studentUser = CreateUser(10, SecurityConstants.STUDENT);
            studentUser.SetupGet(u => u.StudentId).Returns(1004);
            var service = new ExamService(examRepo.Object, mstRepo.Object, stuRepo.Object, attReader.Object, feeGateway.Object, new QuestPdfDocumentRenderer(), studentUser.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.RenderHallTicketPdfAsync(1, 1004));

            examRepo.Setup(r => r.ListHallTicketsAsync(1, 1004, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new HallTicketDto
                    {
                        HallTicketId = 1, ExamCycleId = 1, StudentId = 1004, EnrolmentNo = "VITM26CSE004",
                        StudentName = "Sneha Mukherjee", HallTicketNo = "HT-1-VITM26CSE004",
                        IsPrincipalOverride = true, EligibilityStatus = "Issued"
                    }
                });

            var pdf = await service.RenderHallTicketPdfAsync(1, 1004);
            Assert.NotEmpty(pdf);
        }

        private static Mock<ICurrentUserContext> CreateUser(long userId, string role)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(c => c.IsAuthenticated).Returns(true);
            mock.SetupGet(c => c.UserId).Returns(userId);
            mock.SetupGet(c => c.RoleCodes).Returns(new[] { role });
            mock.Setup(c => c.IsInRole(It.IsAny<string>())).Returns<string>(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
            mock.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)));
            return mock;
        }
    }

    public sealed class ExamApiAndIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private const string LocalDbConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";
        private readonly WebApplicationFactory<Program> _baseFactory;

        public ExamApiAndIntegrationTests(WebApplicationFactory<Program> baseFactory) => _baseFactory = baseFactory;

        [Fact]
        public async Task LockedMarksUpsert_Returns409Conflict_AndStudentBlockedFromProcessingResults()
        {
            var repo = new Mock<IExamRepository>();
            repo.Setup(r => r.UpsertMarkAsync(It.IsAny<SaveExamMarkRequest>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((-3, "Marks are locked; use Moderation / Revaluation workflow to revise.", 11L));

            using var factory = _baseFactory.WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.ConfigureServices(s =>
                {
                    s.RemoveAll<IExamRepository>();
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
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY));
            var lockResp = await client.PostAsJsonAsync("/api/v1/exams/marks", new SaveExamMarkRequest
            {
                ExamCycleId = 1, ExamTypeId = 4, CourseId = 1, StudentId = 1001, MarksObtained = 80m
            });
            Assert.Equal(HttpStatusCode.Conflict, lockResp.StatusCode);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, 1001));
            var stuProcResp = await client.PostAsync("/api/v1/exams/cycles/1/process-results", null);
            Assert.Equal(HttpStatusCode.Forbidden, stuProcResp.StatusCode);
        }

        [Fact]
        public async Task SeededExamTypesCycleAndMarks_LoadFromLocalDb()
        {
            var helper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var repo = new SqlExamRepository(helper);
            var types = await repo.ListTypesAsync();
            Assert.Contains(types, t => t.TypeCode == "SEMEND" && t.WeightagePercent == 50.00m);
            var cycles = await repo.ListCyclesAsync();
            Assert.Contains(cycles, c => c.CycleCode == "DEC-2026-SEM1");
            var marks = await repo.ListMarksAsync(cycles[0].ExamCycleId);
            Assert.True(marks.Count >= 3);
        }

        private static string CreateJwt(string role, long? studentId = null)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, "801"), new(ClaimTypes.Role, role) };
            if (studentId.HasValue) claims.Add(new Claim("cms_student_id", studentId.Value.ToString(CultureInfo.InvariantCulture)));
            var token = new JwtSecurityToken("CMS.Api", "CMS.Web", claims, expires: DateTime.UtcNow.AddMinutes(15), signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
