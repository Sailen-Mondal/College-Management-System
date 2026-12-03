// Author: Anushka
// Date: 2026-12-03
// Purpose: WebApplicationFactory integration tests verifying AttendanceController RBAC, 409 override conflicts, exam eligibility, and Excel export.

using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Attendance;
using CMS.DataAccess.Timetable;
using CMS.Models.Attendance;
using CMS.Models.Common;
using CMS.Models.Timetable;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Attendance
{
    public sealed class AttendanceApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public AttendanceApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task GetSessions_Unauthenticated_Returns401()
        {
            using var client = _baseFactory.CreateClient();
            var response = await client.GetAsync("/api/v1/attendance/sessions");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Student_BlockedFromCaptureAndBiometricImport_Returns403()
        {
            var attRepo = new Mock<IAttendanceRepository>(MockBehavior.Strict);
            var ttRepo = new Mock<ITimetableRepository>(MockBehavior.Strict);

            using var factory = CreateFactory(attRepo.Object, ttRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 1001));

            var captureResp = await client.PostAsJsonAsync("/api/v1/attendance/capture", new CapturePeriodAttendanceRequest
            {
                TimetableEntryId = 1,
                AttendanceDate = new DateTime(2026, 9, 10),
                Markings = new List<StudentAttendanceMarkInput>
                {
                    new StudentAttendanceMarkInput { StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", Status = "P" }
                }
            });
            Assert.Equal(HttpStatusCode.Forbidden, captureResp.StatusCode);

            var bioResp = await client.PostAsJsonAsync("/api/v1/attendance/biometric/import", new BiometricBatchImportRequest
            {
                SourceFormat = "CSV",
                Punches = new List<BiometricPunchInput>
                {
                    new BiometricPunchInput { EmployeeCode = "FAC-CSE-001", DeviceId = "GATE-1", PunchTimeUtc = DateTime.UtcNow, Direction = "IN" }
                }
            });
            Assert.Equal(HttpStatusCode.Forbidden, bioResp.StatusCode);
        }

        [Fact]
        public async Task CaptureAttendance_ExpiredWindowWithoutOverride_Returns409Conflict()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();

            ttRepo.Setup(r => r.GetEntryByIdAsync(11, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TimetableEntryDto
                {
                    TimetableEntryId = 11,
                    AcademicYearId = 1,
                    SectionId = 1,
                    CourseId = 1,
                    FacultyId = 1,
                    DepartmentId = 1,
                    IsActive = true
                });

            attRepo.Setup(r => r.ListSessionsAsync(1, 1, 1, 1, It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AttendanceSessionSummaryDto
                    {
                        SessionId = 99,
                        TimetableEntryId = 11,
                        EditWindowExpiresAtUtc = DateTime.UtcNow.AddHours(-3),
                        IsLocked = false
                    }
                });

            using var factory = CreateFactory(attRepo.Object, ttRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.HOD, departmentId: 1));

            var resp = await client.PostAsJsonAsync("/api/v1/attendance/capture", new CapturePeriodAttendanceRequest
            {
                TimetableEntryId = 11,
                AttendanceDate = new DateTime(2026, 9, 10),
                IsHodOverride = false,
                Markings = new List<StudentAttendanceMarkInput>
                {
                    new StudentAttendanceMarkInput { StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", Status = "P" }
                }
            });

            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
            var envelope = await resp.Content.ReadFromJsonAsync<ApiEnvelope<CapturePeriodAttendanceResultDto>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.Equal(409, envelope.Error?.Status);
        }

        [Fact]
        public async Task ExamEligibilityAndMonthlyExport_Return200AndXlsxWorkbook()
        {
            var attRepo = new Mock<IAttendanceRepository>();
            var ttRepo = new Mock<ITimetableRepository>();

            attRepo.Setup(r => r.GetExamEligibilitySummaryAsync(1, 1, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new ExamAttendanceEligibilityDto
                    {
                        AcademicYearId = 1,
                        SemesterNumber = 1,
                        SectionId = 1,
                        StudentId = 1001,
                        EnrolmentNo = "VITM26CSE001",
                        StudentName = "Rahul Sharma",
                        TotalClasses = 4,
                        AttendedClasses = 4,
                        OverallPercent = 100.00m,
                        EligibilityStatus = "Eligible"
                    }
                });

            attRepo.Setup(r => r.ListMonthlyRegisterAsync(1, 2026, 8, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new MonthlyRegisterEntryDto
                    {
                        AcademicYearId = 1,
                        SectionId = 1,
                        SectionCode = "A",
                        CourseId = 1,
                        CourseCode = "CS101",
                        CourseTitle = "Programming for Problem Solving",
                        StudentId = 1001,
                        EnrolmentNo = "VITM26CSE001",
                        StudentName = "Rahul Sharma",
                        TotalClasses = 4,
                        PresentCount = 4,
                        AttendancePercent = 100.00m
                    }
                });

            using var factory = CreateFactory(attRepo.Object, ttRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.REGISTRAR));

            var eligResp = await client.GetAsync("/api/v1/attendance/exam-eligibility?academicYearId=1&semesterNumber=1");
            Assert.Equal(HttpStatusCode.OK, eligResp.StatusCode);
            var eligEnv = await eligResp.Content.ReadFromJsonAsync<ApiEnvelope<List<ExamAttendanceEligibilityDto>>>(JsonOptions);
            Assert.NotNull(eligEnv);
            Assert.Single(eligEnv.Data!);
            Assert.Equal("Eligible", eligEnv.Data![0].EligibilityStatus);

            var exportResp = await client.GetAsync("/api/v1/attendance/monthly-register/export?academicYearId=1&yearNumber=2026&monthNumber=8");
            var bytes = await exportResp.Content.ReadAsByteArrayAsync();
            Assert.Equal(HttpStatusCode.OK, exportResp.StatusCode);
            Assert.True(bytes.Length > 100);
            Assert.Equal((byte)'P', bytes[0]);
            Assert.Equal((byte)'K', bytes[1]);
        }

        private WebApplicationFactory<Program> CreateFactory(IAttendanceRepository attRepo, ITimetableRepository ttRepo)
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
                    services.RemoveAll<IAttendanceRepository>();
                    services.AddScoped(_ => attRepo);
                    services.RemoveAll<ITimetableRepository>();
                    services.AddScoped(_ => ttRepo);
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
                claims.Add(new Claim("cms_dept_id", departmentId.Value.ToString(CultureInfo.InvariantCulture)));
            }

            if (facultyId.HasValue)
            {
                claims.Add(new Claim("cms_faculty_id", facultyId.Value.ToString(CultureInfo.InvariantCulture)));
            }

            if (studentId.HasValue)
            {
                claims.Add(new Claim("cms_student_id", studentId.Value.ToString(CultureInfo.InvariantCulture)));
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
