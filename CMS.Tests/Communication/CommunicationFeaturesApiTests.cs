// Author: Anushka
// Date: 2026-12-03
// Purpose: WebApplicationFactory API tests verifying RBAC, IDOR enforcement, FluentValidation, and ApiEnvelope for FR-COM-01..04.

using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Moq;
using Xunit;

namespace CMS.Tests.Communication
{
    public sealed class CommunicationFeaturesApiTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string TestSigningKey = "CMS_Comm_Features_Integration_Key_Min_32_Bytes";
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly WebApplicationFactory<Program> _baseFactory;

        public CommunicationFeaturesApiTests(WebApplicationFactory<Program> baseFactory)
        {
            _baseFactory = baseFactory;
        }

        [Fact]
        public async Task Notices_Unauthenticated_Returns401Unauthorized()
        {
            using var client = _baseFactory.CreateClient();
            var response = await client.GetAsync("/api/v1/communication/notices");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task UpsertNotice_AsStudent_Returns403Forbidden()
        {
            var noticeRepo = new Mock<INoticeRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(noticeRepo: noticeRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(7, SecurityConstants.STUDENT));

            var response = await client.PostAsJsonAsync("/api/v1/communication/notices", new UpsertNoticeRequest
            {
                Title = "Student Attempt",
                Category = NoticeCategories.General,
                Priority = NoticePriorities.Normal,
                Body = "Not allowed",
                Status = NoticeStatuses.Published
            });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task UpsertNotice_AsRegistrar_InvalidPayload_Returns400ValidationFailed()
        {
            var noticeRepo = new Mock<INoticeRepository>(MockBehavior.Strict);
            using var factory = CreateFactory(noticeRepo: noticeRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(3, SecurityConstants.REGISTRAR));

            var response = await client.PostAsJsonAsync("/api/v1/communication/notices", new UpsertNoticeRequest
            {
                Title = "",
                Category = "InvalidCat",
                Priority = NoticePriorities.Normal,
                Body = "",
                Status = NoticeStatuses.Published
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<object>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.Equal(400, envelope.Error?.Status);
        }

        [Fact]
        public async Task GetNoticeById_DraftAsStudent_Returns403Forbidden()
        {
            var noticeRepo = new Mock<INoticeRepository>();
            noticeRepo.Setup(r => r.GetNoticeByIdAsync(101, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NoticeDto
                {
                    NoticeId = 101,
                    Title = "Internal Draft Circular",
                    Status = NoticeStatuses.Draft
                });

            using var factory = CreateFactory(noticeRepo: noticeRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(7, SecurityConstants.STUDENT));

            var response = await client.GetAsync("/api/v1/communication/notices/101");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Notifications_CrossUserMarkRead_Returns403Forbidden()
        {
            var inAppRepo = new Mock<IInAppNotificationRepository>();
            inAppRepo.Setup(r => r.GetByIdAsync(33, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InAppNotificationDto
                {
                    InAppNotificationId = 33,
                    UserId = 7,
                    Title = "Sneha Alert"
                });

            using var factory = CreateFactory(inAppRepo: inAppRepo.Object);
            using var client = factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(99, SecurityConstants.STUDENT));

            var response = await client.PostAsync("/api/v1/communication/notifications/33/read", null);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task Events_AsStudentCanList_AndRegistrarCanCreate()
        {
            var eventRepo = new Mock<IAcademicEventRepository>();
            eventRepo.Setup(r => r.ListEventsAsync(null, null, null, null, null, null, SecurityConstants.STUDENT, true, false, 150, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AcademicEventDto { AcademicEventId = 1, Title = "Prayukti 2026", EventType = AcademicEventTypes.Technical, Status = AcademicEventStatuses.Scheduled }
                });
            eventRepo.Setup(r => r.UpsertEventAsync(It.IsAny<UpsertAcademicEventRequest>(), 3, "user.3", It.IsAny<CancellationToken>()))
                .ReturnsAsync(42);

            using var factory = CreateFactory(eventRepo: eventRepo.Object);

            using var studentClient = factory.CreateClient();
            studentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(7, SecurityConstants.STUDENT));
            var listResp = await studentClient.GetAsync("/api/v1/communication/events");
            Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);

            var createDenied = await studentClient.PostAsJsonAsync("/api/v1/communication/events", new UpsertAcademicEventRequest
            {
                Title = "Unauthorized Event",
                EventType = AcademicEventTypes.Academic,
                StartDateTimeUtc = DateTime.UtcNow.AddDays(1),
                EndDateTimeUtc = DateTime.UtcNow.AddDays(1).AddHours(2),
                Status = AcademicEventStatuses.Scheduled
            });
            Assert.Equal(HttpStatusCode.Forbidden, createDenied.StatusCode);

            using var registrarClient = factory.CreateClient();
            registrarClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(3, SecurityConstants.REGISTRAR));
            var createOk = await registrarClient.PostAsJsonAsync("/api/v1/communication/events", new UpsertAcademicEventRequest
            {
                Title = "Convocation 2027",
                EventType = AcademicEventTypes.Convocation,
                StartDateTimeUtc = DateTime.UtcNow.AddDays(10),
                EndDateTimeUtc = DateTime.UtcNow.AddDays(10).AddHours(4),
                Status = AcademicEventStatuses.Scheduled
            });
            Assert.Equal(HttpStatusCode.OK, createOk.StatusCode);
            var envelope = await createOk.Content.ReadFromJsonAsync<ApiEnvelope<long>>(JsonOptions);
            Assert.NotNull(envelope);
            Assert.Equal(42L, envelope.Data);
        }

        [Fact]
        public async Task Helpdesk_EnforcesIdorAcrossStudentsAndReturns409OnClosedComment()
        {
            var helpdeskRepo = new Mock<IHelpdeskRepository>();
            helpdeskRepo.Setup(r => r.GetTicketByIdAsync(71, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HelpdeskTicketDto
                {
                    TicketId = 71,
                    TicketNumber = "HDK-2026-000071",
                    RaisedByUserId = 7,
                    RaisedByName = "Sneha Das",
                    Status = HelpdeskStatuses.Closed
                });

            using var factory = CreateFactory(helpdeskRepo: helpdeskRepo.Object);

            // Cross-student IDOR check returns 403 Forbidden
            using var otherStudentClient = factory.CreateClient();
            otherStudentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(88, SecurityConstants.STUDENT));
            var idorResp = await otherStudentClient.GetAsync("/api/v1/communication/helpdesk/tickets/71");
            Assert.Equal(HttpStatusCode.Forbidden, idorResp.StatusCode);

            // Owner commenting on a Closed ticket returns 409 Conflict
            using var ownerClient = factory.CreateClient();
            ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(7, SecurityConstants.STUDENT));
            var closedCommentResp = await ownerClient.PostAsJsonAsync("/api/v1/communication/helpdesk/tickets/71/comments", new AddHelpdeskCommentRequest
            {
                CommentText = "Follow up on closed ticket"
            });
            Assert.Equal(HttpStatusCode.Conflict, closedCommentResp.StatusCode);
        }

        [Fact]
        public async Task Hod_CannotArchiveCampusWideNoticeOrCancelCampusWideEvent_Returns403Forbidden()
        {
            var noticeRepo = new Mock<INoticeRepository>();
            noticeRepo.Setup(r => r.GetNoticeByIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NoticeDto
                {
                    NoticeId = 1,
                    Title = "Campus Circular",
                    Status = NoticeStatuses.Published,
                    CreatedByUserId = 3,
                    Targets = new List<NoticeTargetDto>
                    {
                        new NoticeTargetDto { TargetRoleCode = "ALL", DepartmentId = null }
                    }
                });

            var eventRepo = new Mock<IAcademicEventRepository>();
            eventRepo.Setup(r => r.GetEventByIdAsync(4, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AcademicEventDto
                {
                    AcademicEventId = 4,
                    DepartmentId = null,
                    Title = "Mid-Term Examination Window",
                    Status = AcademicEventStatuses.Scheduled
                });

            using var factory = CreateFactory(noticeRepo: noticeRepo.Object, eventRepo: eventRepo.Object);
            using var hodClient = factory.CreateClient();
            hodClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateJwt(10, SecurityConstants.HOD, departmentId: 1));

            var archiveResp = await hodClient.PatchAsJsonAsync("/api/v1/communication/notices/1/status", new UpdateNoticeStatusRequest
            {
                NewStatus = NoticeStatuses.Archived
            });
            Assert.Equal(HttpStatusCode.Forbidden, archiveResp.StatusCode);

            var createEventResp = await hodClient.PostAsJsonAsync("/api/v1/communication/events", new UpsertAcademicEventRequest
            {
                DepartmentId = null,
                Title = "Campus Wide Attempt",
                EventType = AcademicEventTypes.Academic,
                StartDateTimeUtc = DateTime.UtcNow.AddDays(5),
                EndDateTimeUtc = DateTime.UtcNow.AddDays(5).AddHours(2),
                Status = AcademicEventStatuses.Scheduled
            });
            Assert.Equal(HttpStatusCode.Forbidden, createEventResp.StatusCode);

            var cancelEventResp = await hodClient.PatchAsJsonAsync("/api/v1/communication/events/4/status", new UpdateAcademicEventStatusRequest
            {
                NewStatus = AcademicEventStatuses.Cancelled
            });
            Assert.Equal(HttpStatusCode.Forbidden, cancelEventResp.StatusCode);
        }

        private WebApplicationFactory<Program> CreateFactory(
            INoticeRepository? noticeRepo = null,
            IInAppNotificationRepository? inAppRepo = null,
            IAcademicEventRepository? eventRepo = null,
            IHelpdeskRepository? helpdeskRepo = null)
        {
            var auditMock = new Mock<IAuditService>();
            auditMock.Setup(a => a.WriteAsync(It.IsAny<AuditLogWriteRequest>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var dispatcherMock = new Mock<INotificationDispatcher>();
            dispatcherMock.Setup(d => d.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(1L);

            return _baseFactory.WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IAuditService>();
                    services.AddScoped(_ => auditMock.Object);
                    services.RemoveAll<INotificationDispatcher>();
                    services.AddSingleton(_ => dispatcherMock.Object);

                    if (noticeRepo != null)
                    {
                        services.RemoveAll<INoticeRepository>();
                        services.AddSingleton(_ => noticeRepo);
                    }
                    if (inAppRepo != null)
                    {
                        services.RemoveAll<IInAppNotificationRepository>();
                        services.AddSingleton(_ => inAppRepo);
                    }
                    if (eventRepo != null)
                    {
                        services.RemoveAll<IAcademicEventRepository>();
                        services.AddSingleton(_ => eventRepo);
                    }
                    if (helpdeskRepo != null)
                    {
                        services.RemoveAll<IHelpdeskRepository>();
                        services.AddSingleton(_ => helpdeskRepo);
                    }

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

        private static string CreateJwt(long userId, string role, long? departmentId = null)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Name, $"user.{userId}"),
                new Claim(ClaimTypes.Role, role)
            };

            if (departmentId.HasValue)
            {
                claims.Add(new Claim("cms_dept_id", departmentId.Value.ToString(CultureInfo.InvariantCulture)));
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
