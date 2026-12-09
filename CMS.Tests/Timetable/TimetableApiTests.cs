// Author: Anushka
// Date: 2026-12-02
// Purpose: WebApplicationFactory integration tests verifying TimetableController RBAC, IDOR checks, 409 Conflict clash responses, substitute endpoints, and PDF export.

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Faculty;
using CMS.DataAccess.Timetable;
using CMS.Models.Common;
using CMS.Models.Faculty;
using CMS.Models.Timetable;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Timetable
{
    public sealed class TimetableApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Integration_Test_Signing_Key_Min_32_Bytes";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public TimetableApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task GetEntries_Unauthenticated_Returns401()
        {
            using var client = _baseFactory.CreateClient();
            var response = await client.GetAsync("/api/v1/timetable/entries");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task Student_CanViewSectionTimetable_ButGets403OnSubstitutesAndScheduleMutations()
        {
            var ttRepo = new Mock<ITimetableRepository>();
            ttRepo.Setup(r => r.ListEntriesAsync(null, null, 1L, null, null, null, null, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 1,
                        AcademicYearId = 1,
                        YearCode = "2026-27",
                        SemesterNumber = 1,
                        SectionId = 1,
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        CourseCode = "CS101",
                        FacultyName = "Dr. Arindam Chatterjee",
                        RoomCode = "AB1-201",
                        SlotCode = "P1",
                        DayOfWeek = 1,
                        LabBatchCode = "ALL",
                        IsActive = true
                    }
                });

            using var factory = CreateFactory(ttRepo.Object, new Mock<IFacultyRepository>().Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 301));

            var okResp = await client.GetAsync("/api/v1/timetable/sections/1");
            Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
            var envelope = await okResp.Content.ReadFromJsonAsync<ApiEnvelope<List<TimetableEntryDto>>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.Single(envelope.Data!);

            var subDenied = await client.GetAsync("/api/v1/timetable/substitutes");
            Assert.Equal(HttpStatusCode.Forbidden, subDenied.StatusCode);

            var mutDenied = await client.PostAsJsonAsync("/api/v1/timetable/entries", new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 1,
                CourseId = 1,
                FacultyId = 1,
                RoomId = 1,
                PeriodSlotId = 1,
                DayOfWeek = 1
            });
            Assert.Equal(HttpStatusCode.Forbidden, mutDenied.StatusCode);
        }

        [Fact]
        public async Task Faculty_CrossFacultyTimetableIdor_Returns403Forbidden()
        {
            var ttRepo = new Mock<ITimetableRepository>(MockBehavior.Strict);
            var facRepo = new Mock<IFacultyRepository>(MockBehavior.Strict);

            using var factory = CreateFactory(ttRepo.Object, facRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.FACULTY, facultyId: 11));

            var response = await client.GetAsync("/api/v1/timetable/faculty/99");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task UpsertEntry_CrossDepartmentHod_Returns403Forbidden()
        {
            var ttRepo = new Mock<ITimetableRepository>();
            ttRepo.Setup(r => r.GetSectionLookupAsync(2, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SectionLookupDto
                {
                    SectionId = 2,
                    AcademicYearId = 1,
                    DepartmentId = 2,
                    ProgramCode = "BTECH-ECE",
                    SectionCode = "A",
                    IsActive = true
                });

            using var factory = CreateFactory(ttRepo.Object, new Mock<IFacultyRepository>().Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.HOD, departmentId: 1, facultyId: 1));

            var response = await client.PostAsJsonAsync("/api/v1/timetable/entries", new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 2,
                CourseId = 1,
                FacultyId = 1,
                RoomId = 1,
                PeriodSlotId = 1,
                DayOfWeek = 1
            });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task UpsertEntry_FourWayClash_Returns409ConflictWithApiEnvelope()
        {
            var ttRepo = new Mock<ITimetableRepository>();
            ttRepo.Setup(r => r.GetSectionLookupAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SectionLookupDto { SectionId = 1, AcademicYearId = 1, DepartmentId = 1, ProgramCode = "BTECH-CSE", SectionCode = "A", IsActive = true });
            ttRepo.Setup(r => r.ListRoomsAsync(null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new RoomDto { RoomId = 10, RoomCode = "AB1-201", IsActive = true } });
            ttRepo.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new PeriodSlotDto
                    {
                        PeriodSlotId = 1,
                        SlotCode = "P1",
                        StartTime = new TimeSpan(9, 30, 0),
                        EndTime = new TimeSpan(10, 25, 0),
                        WorkingDaysCsv = "1,2,3,4,5,6",
                        IsBreak = false,
                        IsActive = true
                    }
                });
            ttRepo.Setup(r => r.ListEntriesAsync(1, null, null, null, null, null, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 55,
                        AcademicYearId = 1,
                        SemesterNumber = 1,
                        DayOfWeek = 1,
                        PeriodSlotId = 1,
                        SlotCode = "P1",
                        StartTime = new TimeSpan(9, 30, 0),
                        EndTime = new TimeSpan(10, 25, 0),
                        SectionId = 1,
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        CourseId = 1,
                        CourseCode = "CS101",
                        FacultyId = 5,
                        FacultyName = "Dr. Arindam Chatterjee",
                        RoomId = 10,
                        RoomCode = "AB1-201",
                        LabBatchCode = "ALL",
                        IsActive = true
                    }
                });

            var facRepo = new Mock<IFacultyRepository>();
            facRepo.Setup(f => f.GetProfileByIdAsync(5, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto { FacultyId = 5, DepartmentId = 1, FullName = "Dr. Arindam Chatterjee", EmploymentStatus = "Active" });

            using var factory = CreateFactory(ttRepo.Object, facRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.HOD, departmentId: 1, facultyId: 5));

            var response = await client.PostAsJsonAsync("/api/v1/timetable/entries", new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 1,
                CourseId = 2,
                FacultyId = 5,
                RoomId = 10,
                PeriodSlotId = 1,
                DayOfWeek = 1,
                SessionType = "Theory",
                LabBatchCode = "ALL"
            });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<long>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.Equal(409, envelope.Error?.Status);
            Assert.NotNull(envelope.Error?.Errors);
            Assert.True(envelope.Error!.Errors.ContainsKey(TimetableEntityConstants.ClashFaculty));
            Assert.True(envelope.Error!.Errors.ContainsKey(TimetableEntityConstants.ClashRoom));
            Assert.True(envelope.Error!.Errors.ContainsKey(TimetableEntityConstants.ClashSectionBatch));
        }

        [Fact]
        public async Task AssignSubstitute_WithoutApprovedLeave_Returns409_AndValidAssignmentReturns200()
        {
            var monDate = new DateTime(2026, 10, 12);
            var ttRepo = new Mock<ITimetableRepository>();
            ttRepo.Setup(r => r.GetEntryByIdAsync(50, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TimetableEntryDto
                {
                    TimetableEntryId = 50,
                    AcademicYearId = 1,
                    SemesterNumber = 1,
                    DepartmentId = 1,
                    ProgramCode = "BTECH-CSE",
                    SectionCode = "B",
                    CourseCode = "CS101",
                    RoomCode = "AB1-202",
                    PeriodSlotId = 2,
                    SlotCode = "P2",
                    StartTime = new TimeSpan(10, 25, 0),
                    EndTime = new TimeSpan(11, 20, 0),
                    DayOfWeek = 1,
                    FacultyId = 2,
                    FacultyName = "Prof. Debolina Sen",
                    IsActive = true
                });
            ttRepo.Setup(r => r.ListEntriesAsync(1, null, null, 1, null, null, 1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<TimetableEntryDto>());
            ttRepo.Setup(r => r.ListSubstitutesAsync(null, null, null, 1, monDate, monDate, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<TimetableSubstituteDto>());
            ttRepo.Setup(r => r.AssignSubstituteAsync(It.IsAny<AssignSubstituteRequest>(), 901, 501, It.IsAny<CancellationToken>()))
                .ReturnsAsync(321);

            var facRepo = new Mock<IFacultyRepository>();
            facRepo.Setup(f => f.GetProfileByIdAsync(1, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new FacultyProfileDto
                {
                    FacultyId = 1,
                    DepartmentId = 1,
                    FullName = "Dr. Arindam Chatterjee",
                    Email = "arindam.chatterjee@vitmkolkata.edu.in",
                    EmploymentStatus = "Active"
                });
            facRepo.Setup(f => f.ListLeaveRequestsAsync(1, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<FacultyLeaveRequestDto>());

            // Initially no approved leave
            facRepo.Setup(f => f.ListLeaveRequestsAsync(2, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<FacultyLeaveRequestDto>());

            var auditMock = new Mock<IAuditService>();
            auditMock.Setup(a => a.WriteAsync(It.IsAny<AuditLogWriteRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var notifyMock = new Mock<INotificationDispatcher>();
            notifyMock.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(1L);

            using var factory = CreateFactory(ttRepo.Object, facRepo.Object, auditMock.Object, notifyMock.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.HOD, departmentId: 1, facultyId: 1));

            var conflictResp = await client.PostAsJsonAsync("/api/v1/timetable/substitutes", new AssignSubstituteRequest
            {
                TimetableEntryId = 50,
                SubstitutionDate = monDate,
                SubstituteFacultyId = 1
            });
            Assert.Equal(HttpStatusCode.Conflict, conflictResp.StatusCode);

            // Now approve leave and retry
            facRepo.Setup(f => f.ListLeaveRequestsAsync(2, null, null, null, monDate, monDate, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FacultyLeaveRequestDto { LeaveRequestId = 901, FacultyId = 2, FromDate = monDate, ToDate = monDate, Status = "Approved" }
                });

            var okResp = await client.PostAsJsonAsync("/api/v1/timetable/substitutes", new AssignSubstituteRequest
            {
                TimetableEntryId = 50,
                SubstitutionDate = monDate,
                SubstituteFacultyId = 1,
                Remarks = "Covering Sec B"
            });

            Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
            var envelope = await okResp.Content.ReadFromJsonAsync<ApiEnvelope<long>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.True(envelope.Success);
            Assert.Equal(321L, envelope.Data);
            auditMock.Verify(a => a.WriteAsync(
                It.Is<AuditLogWriteRequest>(x => x.Action == "ASSIGN_SUBSTITUTE" && x.EntityName == "tt.TimetableSubstitutes"),
                It.IsAny<CancellationToken>()), Times.Once);
            notifyMock.Verify(n => n.EnqueueAsync(
                It.Is<NotificationDispatchRequest>(x => x.JobType == "TIMETABLE_SUBSTITUTE_ASSIGNED"),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ExportPdf_AsStudent_ReturnsValidPdfBytes()
        {
            var ttRepo = new Mock<ITimetableRepository>();
            ttRepo.Setup(r => r.GetSectionLookupAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SectionLookupDto { SectionId = 1, DepartmentId = 1, ProgramCode = "BTECH-CSE", SemesterNumber = 1, SectionCode = "A", YearCode = "2026-27", IsActive = true });
            ttRepo.Setup(r => r.ListPeriodSlotsAsync(1, true, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new PeriodSlotDto { PeriodSlotId = 1, SlotCode = "P1", SlotName = "Period 1", PeriodNumber = 1, StartTime = new TimeSpan(9, 30, 0), EndTime = new TimeSpan(10, 25, 0), IsActive = true } });
            ttRepo.Setup(r => r.ListEntriesAsync(1, 1, 1L, null, null, null, null, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new TimetableEntryDto
                    {
                        TimetableEntryId = 1,
                        AcademicYearId = 1,
                        YearCode = "2026-27",
                        SemesterNumber = 1,
                        SectionId = 1,
                        ProgramCode = "BTECH-CSE",
                        SectionCode = "A",
                        CourseCode = "CS101",
                        FacultyName = "Dr. Arindam Chatterjee",
                        RoomCode = "AB1-201",
                        PeriodSlotId = 1,
                        SlotCode = "P1",
                        DayOfWeek = 1,
                        LabBatchCode = "ALL",
                        IsActive = true
                    }
                });

            using var factory = CreateFactory(ttRepo.Object, new Mock<IFacultyRepository>().Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 301));

            var response = await client.GetAsync("/api/v1/timetable/export/pdf?viewType=section&targetId=1&academicYearId=1&semesterNumber=1");
            var bytes = await response.Content.ReadAsByteArrayAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
            Assert.True(bytes.Length > 200);
            Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        }

        [Fact]
        public async Task Student_QueryEntriesByFacultyId_Returns403Forbidden()
        {
            var ttRepo = new Mock<ITimetableRepository>(MockBehavior.Strict);
            var facRepo = new Mock<IFacultyRepository>(MockBehavior.Strict);

            using var factory = CreateFactory(ttRepo.Object, facRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.STUDENT, studentId: 301));

            var response = await client.GetAsync("/api/v1/timetable/entries?facultyId=1");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task CheckClashes_InactivePeriodSlot_Returns409Conflict()
        {
            var ttRepo = new Mock<ITimetableRepository>();
            ttRepo.Setup(r => r.ListPeriodSlotsAsync(1, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new PeriodSlotDto
                    {
                        PeriodSlotId = 9,
                        SlotCode = "P9",
                        SlotName = "Retired Slot",
                        StartTime = new TimeSpan(17, 0, 0),
                        EndTime = new TimeSpan(17, 50, 0),
                        WorkingDaysCsv = "1,2,3,4,5",
                        IsBreak = false,
                        IsActive = false
                    }
                });

            using var factory = CreateFactory(ttRepo.Object, new Mock<IFacultyRepository>().Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(SecurityConstants.HOD, departmentId: 1, facultyId: 1));

            var response = await client.PostAsJsonAsync("/api/v1/timetable/entries/check-clashes", new UpsertTimetableEntryRequest
            {
                AcademicYearId = 1,
                SemesterNumber = 1,
                SectionId = 1,
                CourseId = 1,
                FacultyId = 1,
                RoomId = 1,
                PeriodSlotId = 9,
                DayOfWeek = 1
            });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<TimetableClashCheckResultDto>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.Equal(409, envelope.Error?.Status);
        }

        private WebApplicationFactory<Program> CreateFactory(
            ITimetableRepository timetableRepository,
            IFacultyRepository facultyRepository,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null)
        {
            var auditMock = new Mock<IAuditService>();
            auditMock.Setup(a => a.WriteAsync(It.IsAny<AuditLogWriteRequest>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            var notifyMock = new Mock<INotificationDispatcher>();
            notifyMock.Setup(n => n.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(1L);

            var effectiveAudit = auditService ?? auditMock.Object;
            var effectiveNotify = notificationDispatcher ?? notifyMock.Object;

            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<ITimetableRepository>();
                    services.AddScoped(_ => timetableRepository);
                    services.RemoveAll<IFacultyRepository>();
                    services.AddScoped(_ => facultyRepository);
                    services.RemoveAll<IAuditService>();
                    services.AddScoped(_ => effectiveAudit);
                    services.RemoveAll<INotificationDispatcher>();
                    services.AddScoped(_ => effectiveNotify);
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
