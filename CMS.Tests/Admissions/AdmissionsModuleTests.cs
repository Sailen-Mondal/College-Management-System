// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit, API, and LocalDB tests for Module 03 Admissions (Open-First quota waterfall, magic-byte upload guard, SIS auto-enrol).

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CMS.Business.Admissions;
using CMS.Business.Common;
using CMS.DataAccess.Admissions;
using CMS.DataAccess.Core;
using CMS.Models.Admissions;
using CMS.Models.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Admissions
{
    public sealed class AdmissionsServiceTests
    {
        [Fact]
        public async Task GenerateMeritList_AppliesOpenFirstVerticalQuotaWaterfall()
        {
            var repo = new Mock<IAdmissionsRepository>();
            var registrar = CreateUser(10, SecurityConstants.REGISTRAR);

            repo.Setup(r => r.ListCyclesAsync(null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AdmissionCycleDto { CycleId = 1, TotalIntake = 2, GeneralSeats = 1, ObcNclSeats = 1 }
                });

            repo.Setup(r => r.ListApplicationsAsync(1, null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AdmissionApplicationDto { ApplicationId = 11, Category = "OBC-NCL", PaymentStatus = "Paid", ScrutinyStatus = "Verified", MeritIndexScore = 190m },
                    new AdmissionApplicationDto { ApplicationId = 12, Category = "General", PaymentStatus = "Paid", ScrutinyStatus = "Verified", MeritIndexScore = 180m },
                    new AdmissionApplicationDto { ApplicationId = 13, Category = "OBC-NCL", PaymentStatus = "Paid", ScrutinyStatus = "Verified", MeritIndexScore = 170m }
                });

            repo.Setup(r => r.SaveMeritSlotAsync(It.IsAny<long>(), It.IsAny<int>(), It.IsAny<string>(), true, 10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = new AdmissionsService(repo.Object, new Mock<IFileStorageService>().Object, new MagicByteAntivirusScanner(), new Mock<IStudentEnrolmentService>().Object, registrar.Object);
            var res = await service.GenerateMeritListAsync(1);

            Assert.Equal(2, res.ShortlistedCount);
            // Application 11 (OBC-NCL, top score 190) wins Open-First General seat #1; Application 13 wins reserved OBC-NCL seat #2.
            repo.Verify(r => r.SaveMeritSlotAsync(11, 1, "General", true, 10, It.IsAny<CancellationToken>()), Times.Once);
            repo.Verify(r => r.SaveMeritSlotAsync(13, 2, "OBC-NCL", true, 10, It.IsAny<CancellationToken>()), Times.Once);
            repo.Verify(r => r.SaveMeritSlotAsync(12, It.IsAny<int>(), It.IsAny<string>(), true, 10, It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task TransitionToAdmitted_AutoEnrolsIntoSisAndNotifiesApplicant()
        {
            var repo = new Mock<IAdmissionsRepository>();
            var enrolSvc = new Mock<IStudentEnrolmentService>();
            var notify = new Mock<INotificationDispatcher>();
            var registrar = CreateUser(10, SecurityConstants.REGISTRAR);

            repo.Setup(r => r.GetApplicationAsync(5, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AdmissionApplicationDto
                {
                    ApplicationId = 5,
                    ApplicationNo = "ADM26-001-0005",
                    AcademicYearId = 1,
                    ProgramId = 1,
                    FullName = "Arjun Verma",
                    DateOfBirth = new DateTime(2008, 3, 10),
                    Gender = "Male",
                    Category = "General",
                    Email = "arjun@example.in",
                    Mobile = "+919830091001",
                    PaymentStatus = "Paid",
                    ScrutinyStatus = "Shortlisted"
                });

            enrolSvc.Setup(s => s.CreateOrGetFromAdmissionAsync(It.IsAny<StudentEnrolmentContractRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StudentEnrolmentContractResult { StudentId = 1008, EnrolmentNo = "VITM26CSE108", CreatedNew = true });

            notify.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(1L);

            var service = new AdmissionsService(repo.Object, new Mock<IFileStorageService>().Object, new MagicByteAntivirusScanner(), enrolSvc.Object, registrar.Object, null, notify.Object);
            await service.TransitionStageAsync(5, new TransitionScrutinyStageRequest { ToStatus = "Admitted" });

            repo.Verify(r => r.UpdateStageAsync(5, "Admitted", null, 10, 1008, "VITM26CSE108", It.IsAny<CancellationToken>()), Times.Once);
            notify.Verify(n => n.EnqueueAsync(It.Is<NotificationDispatchRequest>(d => d.Recipient == "arjun@example.in"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UploadDocument_RejectsExecutableSpoofedAsPdf()
        {
            var repo = new Mock<IAdmissionsRepository>();
            repo.Setup(r => r.GetApplicationAsync(5, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AdmissionApplicationDto { ApplicationId = 5, ApplicationNo = "ADM26-001-0005" });

            var service = new AdmissionsService(repo.Object, new LocalDiskFileStorageService(), new MagicByteAntivirusScanner(), new Mock<IStudentEnrolmentService>().Object);
            await using var exeStream = new MemoryStream(Encoding.ASCII.GetBytes("MZ-not-a-pdf"));

            await Assert.ThrowsAsync<ArgumentException>(() =>
                service.UploadDocumentAsync(5, "Marksheet12th", "fake.pdf", "application/pdf", exeStream));
        }

        [Theory]
        [InlineData("not-an-email", "+919830011223")]
        [InlineData("applicant@localhost", "+919830011223")]
        [InlineData("applicant@example..com", "+919830011223")]
        [InlineData("applicant@example.com", "12345")]
        [InlineData("applicant@example.com", "1234567890")]
        public async Task SubmitApplication_RejectsInvalidEmailOrMobile(string email, string mobile)
        {
            var repo = new Mock<IAdmissionsRepository>();
            var service = new AdmissionsService(repo.Object, new Mock<IFileStorageService>().Object, new MagicByteAntivirusScanner(), new Mock<IStudentEnrolmentService>().Object);

            await Assert.ThrowsAsync<ArgumentException>(() => service.SubmitApplicationAsync(new SubmitApplicationRequest
            {
                CycleId = 1,
                FullName = "Priya Sen",
                DateOfBirth = new DateTime(2007, 5, 14),
                Category = "General",
                Email = email,
                Mobile = mobile,
                TwelfthPercent = 88.50m,
                EntranceScore = 165.00m
            }));

            repo.Verify(r => r.SubmitApplicationAsync(It.IsAny<SubmitApplicationRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task SubmitApplication_NormalizesTrimmedEmailAndTenDigitMobile()
        {
            var repo = new Mock<IAdmissionsRepository>();
            SubmitApplicationRequest? captured = null;
            repo.Setup(r => r.SubmitApplicationAsync(It.IsAny<SubmitApplicationRequest>(), It.IsAny<CancellationToken>()))
                .Callback<SubmitApplicationRequest, CancellationToken>((req, _) => captured = req)
                .ReturnsAsync(new SubmitApplicationResultDto { ResultCode = 0, ApplicationId = 42, ApplicationNo = "ADM26-001-0042" });

            var service = new AdmissionsService(repo.Object, new Mock<IFileStorageService>().Object, new MagicByteAntivirusScanner(), new Mock<IStudentEnrolmentService>().Object);
            var res = await service.SubmitApplicationAsync(new SubmitApplicationRequest
            {
                CycleId = 1,
                FullName = "  Priya Sen  ",
                DateOfBirth = new DateTime(2007, 5, 14),
                Category = "General",
                Email = "  priya.sen@example.in  ",
                Mobile = "9830011223",
                TwelfthPercent = 88.50m,
                EntranceScore = 165.00m
            });

            Assert.Equal("ADM26-001-0042", res.ApplicationNo);
            Assert.NotNull(captured);
            Assert.Equal("Priya Sen", captured!.FullName);
            Assert.Equal("priya.sen@example.in", captured.Email);
            Assert.Equal("+919830011223", captured.Mobile);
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

    public sealed class AdmissionsApiAndIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string LocalDbConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";
        private readonly WebApplicationFactory<Program> _baseFactory;

        public AdmissionsApiAndIntegrationTests(WebApplicationFactory<Program> baseFactory) => _baseFactory = baseFactory;

        [Fact]
        public async Task AnonymousApplicant_CanFetchCyclesAndSubmit_WhileApplicationsListRequiresAuth()
        {
            var repo = new Mock<IAdmissionsRepository>();
            repo.Setup(r => r.ListCyclesAsync(null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new AdmissionCycleDto { CycleId = 1, CycleCode = "ADM-2026-CSE", Title = "B.Tech CSE" } });
            repo.Setup(r => r.SubmitApplicationAsync(It.IsAny<SubmitApplicationRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SubmitApplicationResultDto { ResultCode = 0, ApplicationId = 10, ApplicationNo = "ADM26-001-0010" });

            using var factory = _baseFactory.WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.ConfigureServices(s =>
                {
                    s.RemoveAll<IAdmissionsRepository>();
                    s.AddScoped(_ => repo.Object);
                    s.RemoveAll<INotificationDispatcher>();
                    var notify = new Mock<INotificationDispatcher>();
                    notify.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(1L);
                    s.AddScoped(_ => notify.Object);
                });
            });

            using var client = factory.CreateClient();
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/admissions/cycles")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/admissions/applications")).StatusCode);

            var applyResp = await client.PostAsJsonAsync("/api/v1/admissions/apply", new SubmitApplicationRequest
            {
                CycleId = 1,
                FullName = "Public Applicant",
                Email = "applicant@example.in",
                Mobile = "+919800001111",
                TwelfthPercent = 92.00m,
                EntranceScore = 175.00m
            });
            Assert.Equal(HttpStatusCode.OK, applyResp.StatusCode);
        }

        [Fact]
        public async Task AnonymousApplicant_InvalidEmailAndMobile_ReturnsValidationProblemDetails()
        {
            var repo = new Mock<IAdmissionsRepository>();

            using var factory = _baseFactory.WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.ConfigureServices(s =>
                {
                    s.RemoveAll<IAdmissionsRepository>();
                    s.AddScoped(_ => repo.Object);
                });
            });

            using var client = factory.CreateClient();
            var applyResp = await client.PostAsJsonAsync("/api/v1/admissions/apply", new SubmitApplicationRequest
            {
                CycleId = 1,
                FullName = "Public Applicant",
                DateOfBirth = new DateTime(2007, 5, 14),
                Email = "invalid@localhost",
                Mobile = "12345",
                TwelfthPercent = 92.00m,
                EntranceScore = 175.00m
            });

            Assert.Equal(HttpStatusCode.BadRequest, applyResp.StatusCode);
            var envelope = await applyResp.Content.ReadFromJsonAsync<ApiEnvelope<object>>();
            Assert.NotNull(envelope);
            Assert.False(envelope!.Success);
            Assert.NotNull(envelope.Error);
            Assert.True(envelope.Error!.Errors.ContainsKey("Email"));
            Assert.True(envelope.Error.Errors.ContainsKey("Mobile"));
        }

        [Fact]
        public async Task AnonymousApplicant_PaymentWithoutOwnershipProof_Returns403Forbidden()
        {
            var repo = new Mock<IAdmissionsRepository>();

            using var factory = _baseFactory.WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.ConfigureServices(s =>
                {
                    s.RemoveAll<IAdmissionsRepository>();
                    s.AddScoped(_ => repo.Object);
                });
            });

            using var client = factory.CreateClient();
            var payResp = await client.PostAsJsonAsync("/api/v1/admissions/applications/5/payment", new RecordApplicationPaymentRequest
            {
                PaymentReference = "RZP-ADM-TEST-1"
            });

            Assert.Equal(HttpStatusCode.Forbidden, payResp.StatusCode);
            repo.Verify(r => r.RecordPaymentAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task SeededAdmissionCyclesAndAnalytics_LoadFromLocalDb()
        {
            var helper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var repo = new SqlAdmissionsRepository(helper);
            var cycles = await repo.ListCyclesAsync();
            Assert.Contains(cycles, c => c.CycleCode == "ADM-2026-CSE");
            var analytics = await repo.GetAnalyticsSummaryAsync();
            Assert.NotEmpty(analytics);
        }
    }
}
