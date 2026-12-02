// Author: Anushka
// Date: 2026-12-02
// Purpose: WebApplicationFactory integration tests verifying FacultyController RBAC, IDOR checks, FluentValidation, and payroll Excel export.

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Faculty;
using CMS.Models.Common;
using CMS.Models.Faculty;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Faculty
{
    public sealed class FacultyApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public FacultyApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task GetProfiles_Unauthenticated_Returns401()
        {
            using var client = _baseFactory.CreateClient();
            var response = await client.GetAsync("/api/v1/faculty/profiles");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task GetProfiles_AsStudent_Returns403Forbidden()
        {
            var repoMock = new Mock<IFacultyRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 301));

            var response = await client.GetAsync("/api/v1/faculty/profiles");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task GetDirectory_AsStudent_ReturnsNonPiiSummary()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.ListProfilesAsync(null, null, "Active", null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FacultyProfileDto
                    {
                        FacultyId = 1,
                        DepartmentId = 1,
                        DepartmentCode = "CSE",
                        DepartmentName = "Computer Science",
                        EmployeeCode = "FAC-CSE-001",
                        FullName = "Dr. Arindam Chatterjee",
                        Designation = "Professor & HOD",
                        IsHod = true,
                        OfficeRoom = "CSE-HOD-101"
                    }
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 301));

            var response = await client.GetAsync("/api/v1/faculty/directory");
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<List<FacultyDirectoryItemDto>>>(JsonOptions);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.Single(envelope.Data!);
            Assert.Equal("Dr. Arindam Chatterjee", envelope.Data![0].FullName);
        }

        [Fact]
        public async Task UpsertProfile_AsRegistrar_ValidatesAndReturnsId()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.UpsertProfileAsync(It.IsAny<UpsertFacultyProfileRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(15);
            repoMock.Setup(r => r.InitializeLeaveBalancesForFacultyAsync(15, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(5);

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.REGISTRAR));

            var response = await client.PostAsJsonAsync("/api/v1/faculty/profiles", new UpsertFacultyProfileRequest
            {
                DepartmentId = 1,
                EmployeeCode = "FAC-CSE-015",
                FirstName = "Sourav",
                LastName = "Ganguly",
                Email = "sourav.ganguly@vitmkolkata.edu.in",
                DateOfJoining = new DateTime(2025, 7, 1),
                Designation = "Assistant Professor",
                Qualification = "M.Tech (CSE)",
                EmploymentType = "Permanent",
                EmploymentStatus = "Active",
                ExperienceYears = 4m,
                MaxWeeklyHours = 18
            });

            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<long>>(JsonOptions);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.Equal(15L, envelope.Data);
        }

        [Fact]
        public async Task UpsertAllocation_AsFacultyRole_Returns403Forbidden()
        {
            var repoMock = new Mock<IFacultyRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY, facultyId: 11));

            var response = await client.PostAsJsonAsync("/api/v1/faculty/allocations", new UpsertSubjectAllocationRequest
            {
                FacultyId = 11,
                CourseId = 1,
                SectionId = 1,
                AcademicYearId = 1,
                SemesterNumber = 1,
                WeeklyHours = 4m
            });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task ApplyLeave_InsufficientBalance_Returns409Conflict()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.ListLeaveBalancesAsync(11, 1, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new LeaveBalanceDto
                    {
                        LeaveBalanceId = 1,
                        FacultyId = 11,
                        AcademicYearId = 1,
                        LeaveTypeId = 1,
                        LeaveCode = "CL",
                        AllocatedDays = 12m,
                        UsedDays = 12m,
                        PendingDays = 0m,
                        RemainingDays = 0m
                    }
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY, facultyId: 11));

            var response = await client.PostAsJsonAsync("/api/v1/faculty/leaves", new ApplyFacultyLeaveRequest
            {
                FacultyId = 11,
                AcademicYearId = 1,
                LeaveTypeId = 1,
                FromDate = new DateTime(2026, 12, 10),
                ToDate = new DateTime(2026, 12, 11),
                Reason = "Family function"
            });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<long>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.Equal(409, envelope.Error?.Status);
        }

        [Fact]
        public async Task ApplyLeave_CrossFacultyIdor_Returns403Forbidden()
        {
            var repoMock = new Mock<IFacultyRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY, facultyId: 11));

            var response = await client.PostAsJsonAsync("/api/v1/faculty/leaves", new ApplyFacultyLeaveRequest
            {
                FacultyId = 99,
                AcademicYearId = 1,
                LeaveTypeId = 1,
                FromDate = new DateTime(2026, 12, 10),
                ToDate = new DateTime(2026, 12, 10),
                Reason = "Unauthorized leave target"
            });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task ExportMonthlyPayroll_AsAccountant_ReturnsValidXlsxFile()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.GetMonthlyPayrollSummaryAsync(2026, 10, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FacultyPayrollMonthlyDto
                    {
                        FacultyId = 1,
                        EmployeeCode = "FAC-CSE-001",
                        FacultyName = "Dr. Arindam Chatterjee",
                        DepartmentCode = "CSE",
                        Designation = "Professor & HOD",
                        EmploymentType = "Permanent",
                        TotalCalendarDays = 31,
                        HolidayDays = 2,
                        WorkingDays = 25,
                        PaidLeaveDays = 0m,
                        UnpaidLeaveDays = 0m,
                        PendingLeaveDays = 0m,
                        PayableDays = 31m
                    }
                });

            using var factory = CreateFactory(repoMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.ACCOUNTANT));

            var response = await client.GetAsync("/api/v1/faculty/payroll/export?year=2026&month=10");
            var bytes = await response.Content.ReadAsByteArrayAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(bytes.Length > 100);
            Assert.Equal((byte)'P', bytes[0]);
            Assert.Equal((byte)'K', bytes[1]);
        }

        [Fact]
        public async Task SubmitFeedback_AsStudentSucceedsAndAsFacultyReturns403()
        {
            var repoMock = new Mock<IFacultyRepository>();
            repoMock.Setup(r => r.SubmitFeedbackAsync(It.IsAny<SubmitFacultyFeedbackRequest>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(88);

            using var factory = CreateFactory(repoMock.Object);

            using var facultyClient = factory.CreateClient();
            facultyClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY, facultyId: 11));
            var deniedResp = await facultyClient.PostAsJsonAsync("/api/v1/faculty/feedback", new SubmitFacultyFeedbackRequest
            {
                FacultyId = 10,
                CourseId = 1,
                AcademicYearId = 1,
                SemesterNumber = 1
            });
            Assert.Equal(HttpStatusCode.Forbidden, deniedResp.StatusCode);

            using var studentClient = factory.CreateClient();
            studentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 301));
            var okResp = await studentClient.PostAsJsonAsync("/api/v1/faculty/feedback", new SubmitFacultyFeedbackRequest
            {
                FacultyId = 10,
                CourseId = 1,
                AcademicYearId = 1,
                SemesterNumber = 1,
                TeachingClarityRating = 5,
                PunctualityRating = 5,
                SubjectKnowledgeRating = 4,
                InteractionRating = 5,
                Comments = "Very clear explanation"
            });

            Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
            var envelope = await okResp.Content.ReadFromJsonAsync<ApiEnvelope<long>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.Equal(88L, envelope.Data);
        }

        private WebApplicationFactory<Program> CreateFactory(IFacultyRepository repository)
        {
            var auditMock = new Mock<IAuditService>();
            auditMock
                .Setup(a => a.WriteAsync(It.IsAny<AuditLogWriteRequest>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var notificationMock = new Mock<INotificationDispatcher>();
            notificationMock
                .Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1L);

            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IFacultyRepository>();
                    services.AddScoped(_ => repository);
                    services.RemoveAll<IAuditService>();
                    services.AddScoped(_ => auditMock.Object);
                    services.RemoveAll<INotificationDispatcher>();
                    services.AddScoped(_ => notificationMock.Object);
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

        private static string CreateJwt(string role, long? departmentId = null, long? facultyId = null, long? studentId = null)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "501"),
                new Claim(ClaimTypes.Name, $"test.{role.ToLowerInvariant()}"),
                new Claim(ClaimTypes.Role, role)
            };

            if (departmentId.HasValue)
            {
                claims.Add(new Claim("cms_dept_id", departmentId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            if (facultyId.HasValue)
            {
                claims.Add(new Claim("cms_faculty_id", facultyId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            if (studentId.HasValue)
            {
                claims.Add(new Claim("cms_student_id", studentId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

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
