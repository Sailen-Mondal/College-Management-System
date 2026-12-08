// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit tests for INAPP outbox routing, Notice targeting/dispatch, Notification Bell IDOR, Events, and Helpdesk lifecycle.

using CMS.Business.Common;
using CMS.Business.Communication;
using CMS.DataAccess.Communication;
using CMS.Models.Common;
using CMS.Models.Communication;
using Moq;
using Xunit;

namespace CMS.Tests.Communication
{
    public sealed class CommunicationFeaturesServiceTests
    {
        [Fact]
        public async Task OutboxJobProcessor_RoutesInAppChannelToInAppSender()
        {
            var emailMock = new Mock<IEmailChannelSender>(MockBehavior.Strict);
            var smsMock = new Mock<ISmsChannelSender>(MockBehavior.Strict);
            var inAppMock = new Mock<IInAppChannelSender>();
            inAppMock.Setup(i => i.SendAsync(
                91,
                "student.sneha",
                "Notice: Exam Schedule",
                "Mid-term schedule published.",
                "Notice",
                "/Communication?tab=notices",
                "corr-inapp-1",
                It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var processor = new OutboxJobProcessor(emailMock.Object, smsMock.Object, inAppMock.Object);
            await processor.ProcessJobAsync(new OutboxJobDto
            {
                OutboxJobId = 91,
                JobType = "COM_NOTICE_INAPP",
                Channel = NotificationChannels.InApp,
                Recipient = "student.sneha",
                Subject = "Notice: Exam Schedule",
                PayloadJson = "{\"body\":\"Mid-term schedule published.\",\"category\":\"Notice\",\"linkUrl\":\"/Communication?tab=notices\"}",
                CorrelationId = "corr-inapp-1"
            });

            inAppMock.VerifyAll();
        }

        [Fact]
        public async Task NoticeService_PublishWithDispatch_QueuesOutboxEmailsAndInAppAlertsAndAudits()
        {
            var noticeRepo = new Mock<INoticeRepository>();
            noticeRepo.Setup(r => r.UpsertNoticeAsync(It.IsAny<UpsertNoticeRequest>(), 3, "registrar.priya", It.IsAny<CancellationToken>()))
                .ReturnsAsync(21);
            noticeRepo.Setup(r => r.GetNoticeByIdAsync(21, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NoticeDto
                {
                    NoticeId = 21,
                    NoticeNumber = "CIR-2026-000021",
                    Title = "CSE Hackathon Briefing",
                    Category = NoticeCategories.Event,
                    Priority = NoticePriorities.Important,
                    Summary = "Assemble at Block A Seminar Hall.",
                    Body = "Assemble at Block A Seminar Hall at 10:00 IST.",
                    Status = NoticeStatuses.Published
                });
            noticeRepo.Setup(r => r.GetNoticeTargetRecipientsAsync(21, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new NoticeRecipientDto { UserId = 7, Username = "student.sneha", Email = "sneha@vitmkolkata.edu.in", FullName = "Sneha Das" }
                });

            var inAppRepo = new Mock<IInAppNotificationRepository>();
            inAppRepo.Setup(r => r.CreateForUserAsync(
                7,
                "Notice: CSE Hackathon Briefing",
                "Assemble at Block A Seminar Hall.",
                InAppNotificationCategories.Notice,
                "/Communication?tab=notices",
                null,
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>())).ReturnsAsync(501);

            var dispatcher = new Mock<INotificationDispatcher>();
            dispatcher.Setup(d => d.EnqueueAsync(
                It.Is<NotificationDispatchRequest>(req => req.Channel == NotificationChannels.Email && req.Recipient == "sneha@vitmkolkata.edu.in"),
                It.IsAny<CancellationToken>())).ReturnsAsync(801);

            var userCtx = CreateUserContext(3, "registrar.priya", new[] { SecurityConstants.REGISTRAR });
            var auditMock = new Mock<IAuditService>();

            var service = new NoticeService(noticeRepo.Object, inAppRepo.Object, dispatcher.Object, userCtx.Object, auditMock.Object);
            var id = await service.UpsertNoticeAsync(new UpsertNoticeRequest
            {
                Title = "CSE Hackathon Briefing",
                Category = NoticeCategories.Event,
                Priority = NoticePriorities.Important,
                Summary = "Assemble at Block A Seminar Hall.",
                Body = "Assemble at Block A Seminar Hall at 10:00 IST.",
                Status = NoticeStatuses.Published,
                DispatchEmailOutbox = true,
                DispatchInAppNotification = true,
                Targets = new List<NoticeTargetInput>
                {
                    new NoticeTargetInput { TargetRoleCode = SecurityConstants.STUDENT, DepartmentId = 1 }
                }
            });

            Assert.Equal(21, id);
            dispatcher.Verify(d => d.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>()), Times.Once);
            inAppRepo.Verify(r => r.CreateForUserAsync(7, It.IsAny<string>(), It.IsAny<string>(), InAppNotificationCategories.Notice, "/Communication?tab=notices", null, It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Once);
            auditMock.Verify(a => a.WriteAsync(It.Is<AuditLogWriteRequest>(w => w.Action == "CREATE_NOTICE"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task NoticeService_StudentReadingOtherDepartmentNotice_ThrowsUnauthorized()
        {
            var noticeRepo = new Mock<INoticeRepository>();
            noticeRepo.Setup(r => r.GetNoticeByIdAsync(44, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NoticeDto
                {
                    NoticeId = 44,
                    Title = "ECE Lab Safety",
                    Status = NoticeStatuses.Published,
                    Targets = new List<NoticeTargetDto>
                    {
                        new NoticeTargetDto { TargetRoleCode = SecurityConstants.STUDENT, DepartmentId = 2 }
                    }
                });

            var studentCtx = CreateUserContext(7, "student.sneha", new[] { SecurityConstants.STUDENT }, departmentId: 1);
            var service = new NoticeService(noticeRepo.Object, currentUser: studentCtx.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetNoticeByIdAsync(44));
        }

        [Fact]
        public async Task InAppNotificationService_CrossUserMarkRead_ThrowsUnauthorized()
        {
            var repo = new Mock<IInAppNotificationRepository>();
            repo.Setup(r => r.GetByIdAsync(55, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InAppNotificationDto
                {
                    InAppNotificationId = 55,
                    UserId = 7,
                    Title = "Private Alert"
                });

            var otherStudent = CreateUserContext(99, "student.other", new[] { SecurityConstants.STUDENT });
            var service = new InAppNotificationService(repo.Object, otherStudent.Object);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.MarkAsReadAsync(55));
        }

        [Fact]
        public async Task AcademicEventService_EndBeforeStart_ThrowsArgumentException()
        {
            var repo = new Mock<IAcademicEventRepository>(MockBehavior.Strict);
            var registrarCtx = CreateUserContext(3, "registrar.priya", new[] { SecurityConstants.REGISTRAR });
            var service = new AcademicEventService(repo.Object, registrarCtx.Object);

            await Assert.ThrowsAsync<ArgumentException>(() => service.UpsertEventAsync(new UpsertAcademicEventRequest
            {
                Title = "Invalid Window Event",
                EventType = AcademicEventTypes.Academic,
                StartDateTimeUtc = new DateTime(2026, 9, 10, 12, 0, 0, DateTimeKind.Utc),
                EndDateTimeUtc = new DateTime(2026, 9, 10, 10, 0, 0, DateTimeKind.Utc)
            }));
        }

        [Fact]
        public async Task HelpdeskService_StudentCannotSeeInternalNotesOrPostInternalNotes()
        {
            var repo = new Mock<IHelpdeskRepository>();
            repo.Setup(r => r.GetTicketByIdAsync(12, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HelpdeskTicketDto
                {
                    TicketId = 12,
                    TicketNumber = "HDK-2026-000012",
                    RaisedByUserId = 7,
                    Status = HelpdeskStatuses.InProgress
                });
            repo.Setup(r => r.ListCommentsAsync(12, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new HelpdeskTicketCommentDto { CommentId = 1, TicketId = 12, AuthorName = "Priya Nair", CommentText = "Checking issue.", IsInternalNote = false }
                });

            var studentCtx = CreateUserContext(7, "student.sneha", new[] { SecurityConstants.STUDENT });
            var service = new HelpdeskService(repo.Object, currentUser: studentCtx.Object);

            var detail = await service.GetTicketDetailAsync(12);
            Assert.Single(detail.Comments);
            repo.Verify(r => r.ListCommentsAsync(12, false, It.IsAny<CancellationToken>()), Times.Once);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.AddCommentAsync(12, new AddHelpdeskCommentRequest
            {
                CommentText = "Trying internal note",
                IsInternalNote = true
            }));
        }

        [Fact]
        public async Task HelpdeskService_RejectsInvalidStateTransitionAndAuditsValidOne()
        {
            var repo = new Mock<IHelpdeskRepository>();
            repo.Setup(r => r.GetTicketByIdAsync(18, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HelpdeskTicketDto
                {
                    TicketId = 18,
                    TicketNumber = "HDK-2026-000018",
                    RaisedByUserId = 7,
                    Subject = "Fee Receipt Issue",
                    Status = HelpdeskStatuses.Open
                });
            repo.Setup(r => r.UpdateTicketStatusAsync(18, HelpdeskStatuses.Resolved, 3, "Priya Nair", "Receipt regenerated", It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var registrarCtx = CreateUserContext(3, "registrar.priya", new[] { SecurityConstants.REGISTRAR });
            var auditMock = new Mock<IAuditService>();
            var service = new HelpdeskService(repo.Object, currentUser: registrarCtx.Object, auditService: auditMock.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateTicketStatusAsync(18, new UpdateHelpdeskTicketStatusRequest
            {
                NewStatus = HelpdeskStatuses.Reopened
            }));

            var updated = await service.UpdateTicketStatusAsync(18, new UpdateHelpdeskTicketStatusRequest
            {
                NewStatus = HelpdeskStatuses.Resolved,
                AssignedToUserId = 3,
                AssignedToName = "Priya Nair",
                ResolutionNotes = "Receipt regenerated"
            });

            Assert.Equal(1, updated);
            auditMock.Verify(a => a.WriteAsync(It.Is<AuditLogWriteRequest>(w => w.Action == "UPDATE_HELPDESK_STATUS"), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task NoticeService_HodCannotPublishOrArchiveCampusWideNotice_ButCanReadIt()
        {
            var noticeRepo = new Mock<INoticeRepository>();
            noticeRepo.Setup(r => r.GetNoticeByIdAsync(1, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new NoticeDto
                {
                    NoticeId = 1,
                    NoticeNumber = "VITM-CIR-2026-001",
                    Title = "Campus Commencement",
                    Status = NoticeStatuses.Published,
                    CreatedByUserId = 3,
                    Targets = new List<NoticeTargetDto>
                    {
                        new NoticeTargetDto { TargetRoleCode = "ALL", DepartmentId = null }
                    }
                });

            var hodCtx = CreateUserContext(10, "hod.cse", new[] { SecurityConstants.HOD }, departmentId: 1);
            var service = new NoticeService(noticeRepo.Object, currentUser: hodCtx.Object);

            // HOD can read published campus-wide notice.
            var readNotice = await service.GetNoticeByIdAsync(1);
            Assert.Equal("VITM-CIR-2026-001", readNotice.NoticeNumber);

            // HOD cannot archive or modify a campus-wide notice created by Registrar/Principal.
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateNoticeStatusAsync(1, new UpdateNoticeStatusRequest
            {
                NewStatus = NoticeStatuses.Archived
            }));

            // HOD cannot create a campus-wide notice (empty targets or null DepartmentId).
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpsertNoticeAsync(new UpsertNoticeRequest
            {
                Title = "Global Circular Attempt",
                Category = NoticeCategories.General,
                Priority = NoticePriorities.Normal,
                Body = "Campus wide body",
                Status = NoticeStatuses.Published,
                Targets = new List<NoticeTargetInput>
                {
                    new NoticeTargetInput { TargetRoleCode = "ALL", DepartmentId = null }
                }
            }));
        }

        [Fact]
        public async Task AcademicEventService_HodCannotCreateOrCancelCampusWideEvent_AndListsCampusPlusOwnDept()
        {
            var eventRepo = new Mock<IAcademicEventRepository>();
            eventRepo.Setup(r => r.GetEventByIdAsync(4, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AcademicEventDto
                {
                    AcademicEventId = 4,
                    DepartmentId = null,
                    Title = "Srijan 2027",
                    EventType = AcademicEventTypes.Cultural,
                    Status = AcademicEventStatuses.Scheduled
                });
            eventRepo.Setup(r => r.ListEventsAsync(null, 1, null, null, null, null, "*", true, false, 150, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new AcademicEventDto { AcademicEventId = 4, DepartmentId = null, Title = "Srijan 2027", Status = AcademicEventStatuses.Scheduled },
                    new AcademicEventDto { AcademicEventId = 2, DepartmentId = 1, Title = "Prayukti 2026", AudienceRoleCode = SecurityConstants.STUDENT, Status = AcademicEventStatuses.Scheduled }
                });

            var hodCtx = CreateUserContext(10, "hod.cse", new[] { SecurityConstants.HOD }, departmentId: 1);
            var service = new AcademicEventService(eventRepo.Object, hodCtx.Object);

            var visibleEvents = await service.ListEventsAsync();
            Assert.Equal(2, visibleEvents.Count);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpsertEventAsync(new UpsertAcademicEventRequest
            {
                DepartmentId = null,
                Title = "Campus Wide Attempt",
                EventType = AcademicEventTypes.Academic,
                StartDateTimeUtc = new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc),
                EndDateTimeUtc = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc),
                Status = AcademicEventStatuses.Scheduled
            }));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateEventStatusAsync(4, AcademicEventStatuses.Cancelled));
        }

        [Fact]
        public async Task CommunicationServices_NoticeListInAppAndHelpdeskAndFallbackEmail_WorkCorrectly()
        {
            var noticeRepo = new Mock<INoticeRepository>();
            noticeRepo.Setup(r => r.ListNoticesAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<long?>(), It.IsAny<string?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new NoticeDto { NoticeId = 1, Title = "Circular 1", Status = NoticeStatuses.Published } });
            var adminCtx = CreateUserContext(1, "admin", new[] { SecurityConstants.SUPER_ADMIN });
            var noticeSvc = new NoticeService(noticeRepo.Object, currentUser: adminCtx.Object);
            var list = await noticeSvc.ListNoticesAsync();
            Assert.Single(list);

            var inAppRepo = new Mock<IInAppNotificationRepository>();
            inAppRepo.Setup(r => r.CreateForUserAsync(9, "Alert", "Body", InAppNotificationCategories.Fee, "/Fees", null, "corr-unit-test", It.IsAny<CancellationToken>())).ReturnsAsync(101L);
            inAppRepo.Setup(r => r.BroadcastAsync("STUDENT", null, "Campus Alert", "Msg", InAppNotificationCategories.System, "/Portal", "corr-unit-test", It.IsAny<CancellationToken>())).ReturnsAsync(25);
            inAppRepo.Setup(r => r.ListByUserAsync(1, null, null, 50, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { new InAppNotificationDto { InAppNotificationId = 10, UserId = 1, Title = "Hi" } });
            inAppRepo.Setup(r => r.GetUnreadCountAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(3);
            inAppRepo.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(new InAppNotificationDto { InAppNotificationId = 10, UserId = 1 });
            inAppRepo.Setup(r => r.MarkReadAsync(1, 10, It.IsAny<CancellationToken>())).ReturnsAsync(1);
            inAppRepo.Setup(r => r.MarkReadAsync(1, null, It.IsAny<CancellationToken>())).ReturnsAsync(3);

            var inAppSvc = new InAppNotificationService(inAppRepo.Object, adminCtx.Object);
            Assert.Equal(1, await inAppSvc.CreateNotificationAsync(new CreateInAppNotificationRequest { UserId = 9, Title = "Alert", Message = "Body", Category = InAppNotificationCategories.Fee, LinkUrl = "/Fees" }));
            Assert.Equal(25, await inAppSvc.CreateNotificationAsync(new CreateInAppNotificationRequest { TargetRoleCode = "STUDENT", Title = "Campus Alert", Message = "Msg", Category = InAppNotificationCategories.System, LinkUrl = "/Portal" }));
            Assert.Single(await inAppSvc.ListMyNotificationsAsync());
            Assert.Equal(3, await inAppSvc.GetMyUnreadCountAsync());
            Assert.Equal(1, await inAppSvc.MarkAsReadAsync(10));
            Assert.Equal(3, await inAppSvc.MarkAllAsReadAsync());

            var helpRepo = new Mock<IHelpdeskRepository>();
            helpRepo.Setup(r => r.CreateTicketAsync(1, "admin", SecurityConstants.SUPER_ADMIN, It.IsAny<CreateHelpdeskTicketRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(44L);
            helpRepo.Setup(r => r.ListTicketsAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<long?>(), It.IsAny<string?>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new HelpdeskTicketDto { TicketId = 44, Subject = "Fee Receipt Issue", Status = HelpdeskStatuses.Open, RaisedByUserId = 1 } });
            helpRepo.Setup(r => r.GetTicketByIdAsync(44, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HelpdeskTicketDto { TicketId = 44, Subject = "Fee Receipt Issue", Status = HelpdeskStatuses.Open, RaisedByUserId = 1 });
            helpRepo.Setup(r => r.ListCommentsAsync(44, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<HelpdeskTicketCommentDto>());
            helpRepo.Setup(r => r.AddCommentAsync(44, 1, "admin", SecurityConstants.SUPER_ADMIN, "Checking ledger", false, It.IsAny<CancellationToken>())).ReturnsAsync(501L);
            helpRepo.Setup(r => r.UpdateTicketStatusAsync(44, HelpdeskStatuses.Resolved, 1L, "admin", "Fixed", It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var helpSvc = new HelpdeskService(helpRepo.Object, inAppRepo.Object, adminCtx.Object);
            Assert.Equal(44L, await helpSvc.CreateTicketAsync(new CreateHelpdeskTicketRequest { Subject = "Fee Receipt Issue", Description = "Receipt missing", Category = HelpdeskCategories.Fee, Priority = HelpdeskPriorities.High }));
            Assert.Single(await helpSvc.ListTicketsAsync());
            var detail = await helpSvc.GetTicketDetailAsync(44L);
            Assert.Equal(44L, detail.Ticket.TicketId);
            Assert.Equal(501L, await helpSvc.AddCommentAsync(44L, new AddHelpdeskCommentRequest { CommentText = "Checking ledger" }));
            Assert.Equal(1, await helpSvc.UpdateTicketStatusAsync(44L, new UpdateHelpdeskTicketStatusRequest { NewStatus = HelpdeskStatuses.Resolved, AssignedToUserId = 1L, AssignedToName = "admin", ResolutionNotes = "Fixed" }));

            var emailSender = new Mock<IEmailChannelSender>();
            var processor = new OutboxJobProcessor(emailSender.Object, new Mock<ISmsChannelSender>().Object);
            await processor.ProcessJobAsync(new OutboxJobDto
            {
                OutboxJobId = 99,
                JobType = "FEE_RECEIPT",
                Channel = NotificationChannels.Email,
                Recipient = "rahul@vitmkolkata.edu.in",
                Subject = "Fee Receipt",
                PayloadJson = "{\"receiptNo\":\"REC-1\",\"amountInr\":5000}"
            });
            emailSender.Verify(e => e.SendAsync(
                "rahul@vitmkolkata.edu.in",
                "Fee Receipt",
                It.Is<string>(s => s.Contains("receiptNo") && s.Contains("REC-1")),
                It.IsAny<CancellationToken>()), Times.Once);
        }

        private static Mock<ICurrentUserContext> CreateUserContext(long userId, string username, string[] roles, long? departmentId = null)
        {
            var mock = new Mock<ICurrentUserContext>();
            mock.SetupGet(c => c.IsAuthenticated).Returns(true);
            mock.SetupGet(c => c.UserId).Returns(userId);
            mock.SetupGet(c => c.Username).Returns(username);
            mock.SetupGet(c => c.RoleCodes).Returns(roles);
            mock.SetupGet(c => c.DepartmentId).Returns(departmentId);
            mock.SetupGet(c => c.CorrelationId).Returns("corr-unit-test");
            mock.Setup(c => c.IsInRole(It.IsAny<string>()))
                .Returns((string role) => roles.Contains(role, StringComparer.OrdinalIgnoreCase));
            mock.Setup(c => c.HasAnyRole(It.IsAny<string[]>()))
                .Returns((string[] candidates) => candidates.Any(cand => roles.Contains(cand, StringComparer.OrdinalIgnoreCase)));
            return mock;
        }
    }
}
