// Author: Anushka
// Date: 2026-12-03
// Purpose: LocalDB integration tests verifying seeded Indian comm data, INAPP outbox drain, Notices, Events, and Helpdesk SPs on CMS_Dev.

using CMS.Business.Communication;
using CMS.DataAccess.Communication;
using CMS.DataAccess.Core;
using CMS.DataAccess.MasterData;
using CMS.Models.Common;
using CMS.Models.Communication;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Communication
{
    public sealed class CommunicationFeaturesIntegrationTests
    {
        private const string LocalDbConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";

        [Fact]
        public async Task SeededCommunicationFeatures_LoadCleanlyAcrossAllStoredProcedures()
        {
            var sqlHelper = CreateSqlHelper();
            var noticeRepo = new SqlNoticeRepository(sqlHelper);
            var eventRepo = new SqlAcademicEventRepository(sqlHelper);
            var helpdeskRepo = new SqlHelpdeskRepository(sqlHelper);
            var inAppRepo = new SqlInAppNotificationRepository(sqlHelper);

            var notices = await noticeRepo.ListNoticesAsync(status: NoticeStatuses.Published, maxRows: 50);
            Assert.Contains(notices, n => n.NoticeNumber == "VITM-CIR-2026-001");
            Assert.Contains(notices, n => n.NoticeNumber == "VITM-CIR-2026-002" && n.Targets.Count >= 2);
            Assert.Contains(notices, n => n.NoticeNumber == "VITM-CIR-2026-003");

            var events = await eventRepo.ListEventsAsync(maxRows: 50);
            Assert.Contains(events, e => e.Title.Contains("Prayukti 2026", StringComparison.Ordinal));
            Assert.Contains(events, e => e.Title.Contains("Srijan 2027", StringComparison.Ordinal));

            var cseDept = (await new SqlMasterDataRepository(sqlHelper).ListDepartmentsAsync(activeOnly: true)).First(d => d.DepartmentCode == "CSE");
            var hodEvents = await eventRepo.ListEventsAsync(departmentId: cseDept.DepartmentId, roleCodesCsv: "*", matchAudience: true, maxRows: 50);
            Assert.Contains(hodEvents, e => e.DepartmentId == null && e.Title.Contains("Srijan 2027", StringComparison.Ordinal));
            Assert.Contains(hodEvents, e => e.DepartmentId == cseDept.DepartmentId && e.Title.Contains("Prayukti 2026", StringComparison.Ordinal));

            var tickets = await helpdeskRepo.ListTicketsAsync(maxRows: 50);
            var seededTicket = tickets.FirstOrDefault(t => t.TicketNumber == "HDK-2026-000001");
            Assert.NotNull(seededTicket);
            Assert.True(seededTicket.CommentCount >= 2);

            var publicComments = await helpdeskRepo.ListCommentsAsync(seededTicket.TicketId, includeInternal: false);
            var allComments = await helpdeskRepo.ListCommentsAsync(seededTicket.TicketId, includeInternal: true);
            Assert.DoesNotContain(publicComments, c => c.IsInternalNote);
            Assert.Contains(allComments, c => c.IsInternalNote);

            var snehaUserId = await LookupUserIdAsync("student.sneha");
            var unreadCount = await inAppRepo.GetUnreadCountAsync(snehaUserId);
            Assert.True(unreadCount >= 1);
        }

        [Fact]
        public async Task InAppOutboxJob_DrainsIdempotentlyIntoInAppNotificationsAndMarksRead()
        {
            var sqlHelper = CreateSqlHelper();
            var commRepo = new SqlCommunicationRepository(sqlHelper);
            var outboxRepo = new SqlOutboxRepository(sqlHelper);
            var inAppRepo = new SqlInAppNotificationRepository(sqlHelper);

            var snehaUserId = await LookupUserIdAsync("student.sneha");
            var correlationId = $"it-inapp-{Guid.NewGuid():N}"[..24];
            long? createdJobId = null;

            try
            {
                var dispatcher = new NotificationDispatcher(commRepo);
                createdJobId = await dispatcher.EnqueueAsync(new CMS.Business.Common.NotificationDispatchRequest
                {
                    JobType = "COM_NOTICE_INAPP",
                    Channel = NotificationChannels.InApp,
                    Recipient = "student.sneha",
                    Subject = "Integration Bell Alert",
                    PayloadJson = "{\"body\":\"Verify in-app bell drain.\",\"category\":\"Notice\",\"linkUrl\":\"/Communication?tab=notices\"}",
                    CorrelationId = correlationId
                });

                var optionsMonitor = new StaticOptionsMonitor<NotificationOptions>(new NotificationOptions());
                var processor = new OutboxJobProcessor(
                    new SmtpEmailChannelSender(optionsMonitor),
                    new SmsSandboxChannelSender(commRepo),
                    new InAppChannelSender(inAppRepo));
                var coordinator = new OutboxDrainCoordinator(outboxRepo, processor);

                var drainResult = await coordinator.DrainBatchAsync(50, "it-inapp-worker", 120);
                Assert.True(drainResult.SucceededCount >= 1);

                var rows = await inAppRepo.ListByUserAsync(snehaUserId, unreadOnly: null, maxRows: 50);
                var materialized = rows.FirstOrDefault(r => r.OutboxJobId == createdJobId);
                Assert.NotNull(materialized);
                Assert.False(materialized.IsRead);

                // Calling MaterializeFromOutboxAsync again with same OutboxJobId must remain idempotent.
                var dupCount = await inAppRepo.MaterializeFromOutboxAsync(
                    createdJobId,
                    "student.sneha",
                    "Integration Bell Alert",
                    "Duplicate test",
                    "Notice");
                Assert.Equal(0, dupCount);

                var marked = await inAppRepo.MarkReadAsync(snehaUserId, materialized.InAppNotificationId);
                Assert.Equal(1, marked);
            }
            finally
            {
                if (createdJobId.HasValue)
                {
                    await ExecuteCleanupSqlAsync(
                        "DELETE FROM [comm].[InAppNotifications] WHERE [OutboxJobId] = @Id; DELETE FROM [comm].[OutboxJobs] WHERE [OutboxJobId] = @Id;",
                        createdJobId.Value);
                }
            }
        }

        [Fact]
        public async Task NoticeEventAndHelpdesk_CrudAndTargetingRoundTripOnLocalDb()
        {
            var sqlHelper = CreateSqlHelper();
            var noticeRepo = new SqlNoticeRepository(sqlHelper);
            var eventRepo = new SqlAcademicEventRepository(sqlHelper);
            var helpdeskRepo = new SqlHelpdeskRepository(sqlHelper);
            var mstRepo = new SqlMasterDataRepository(sqlHelper);

            var cseDept = (await mstRepo.ListDepartmentsAsync(activeOnly: true)).First(d => d.DepartmentCode == "CSE");
            var eceDept = (await mstRepo.ListDepartmentsAsync(activeOnly: true)).First(d => d.DepartmentCode == "ECE");
            var activeYear = (await mstRepo.ListAcademicYearsAsync()).First(y => y.YearCode == "2026-27");
            var snehaUserId = await LookupUserIdAsync("student.sneha");
            var priyaUserId = await LookupUserIdAsync("registrar.priya");

            long? noticeId = null;
            long? eventId = null;
            long? ticketId = null;

            try
            {
                noticeId = await noticeRepo.UpsertNoticeAsync(
                    new UpsertNoticeRequest
                    {
                        Title = $"IT Notice {Guid.NewGuid():N}"[..32],
                        Category = NoticeCategories.Academic,
                        Priority = NoticePriorities.Important,
                        Summary = "CSE only test notice",
                        Body = "Body for CSE students",
                        Status = NoticeStatuses.Published,
                        AcademicYearId = activeYear.AcademicYearId,
                        Targets = new List<NoticeTargetInput>
                        {
                            new NoticeTargetInput { TargetRoleCode = SecurityConstants.STUDENT, DepartmentId = cseDept.DepartmentId }
                        }
                    },
                    priyaUserId,
                    "registrar.priya");

                var cseVisible = await noticeRepo.ListNoticesAsync(
                    status: NoticeStatuses.Published,
                    roleCodesCsv: SecurityConstants.STUDENT,
                    departmentId: cseDept.DepartmentId,
                    matchTargetsOnly: true);
                Assert.Contains(cseVisible, n => n.NoticeId == noticeId.Value);

                var eceVisible = await noticeRepo.ListNoticesAsync(
                    status: NoticeStatuses.Published,
                    roleCodesCsv: SecurityConstants.STUDENT,
                    departmentId: eceDept.DepartmentId,
                    matchTargetsOnly: true);
                Assert.DoesNotContain(eceVisible, n => n.NoticeId == noticeId.Value);

                eventId = await eventRepo.UpsertEventAsync(
                    new UpsertAcademicEventRequest
                    {
                        AcademicYearId = activeYear.AcademicYearId,
                        DepartmentId = cseDept.DepartmentId,
                        Title = $"IT Event {Guid.NewGuid():N}"[..32],
                        EventType = AcademicEventTypes.Workshop,
                        Venue = "CSE Lab 1",
                        StartDateTimeUtc = new DateTime(2026, 11, 10, 9, 0, 0, DateTimeKind.Utc),
                        EndDateTimeUtc = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc),
                        AudienceRoleCode = SecurityConstants.STUDENT,
                        Status = AcademicEventStatuses.Scheduled
                    },
                    priyaUserId,
                    "registrar.priya");

                var loadedEvent = await eventRepo.GetEventByIdAsync(eventId.Value);
                Assert.NotNull(loadedEvent);
                Assert.Equal(AcademicEventTypes.Workshop, loadedEvent.EventType);

                ticketId = await helpdeskRepo.CreateTicketAsync(
                    snehaUserId,
                    "Sneha Das",
                    SecurityConstants.STUDENT,
                    new CreateHelpdeskTicketRequest
                    {
                        DepartmentId = cseDept.DepartmentId,
                        Category = HelpdeskCategories.Library,
                        Priority = HelpdeskPriorities.Medium,
                        Subject = "IT Test Book Renewal Grievance",
                        Description = "Testing helpdesk comment and status lifecycle."
                    });

                await helpdeskRepo.AddCommentAsync(ticketId.Value, priyaUserId, "Priya Nair", SecurityConstants.REGISTRAR, "Internal triage note", true);
                await helpdeskRepo.AddCommentAsync(ticketId.Value, priyaUserId, "Priya Nair", SecurityConstants.REGISTRAR, "Renewed for 14 days", false);
                await helpdeskRepo.UpdateTicketStatusAsync(ticketId.Value, HelpdeskStatuses.Resolved, priyaUserId, "Priya Nair", "Resolved cleanly");

                var loadedTicket = await helpdeskRepo.GetTicketByIdAsync(ticketId.Value);
                Assert.NotNull(loadedTicket);
                Assert.Equal(HelpdeskStatuses.Resolved, loadedTicket.Status);
                Assert.Equal(2, loadedTicket.CommentCount);
            }
            finally
            {
                if (ticketId.HasValue)
                {
                    await ExecuteCleanupSqlAsync("DELETE FROM [comm].[HelpdeskTickets] WHERE [TicketId] = @Id;", ticketId.Value);
                }
                if (eventId.HasValue)
                {
                    await ExecuteCleanupSqlAsync("DELETE FROM [comm].[AcademicEvents] WHERE [AcademicEventId] = @Id;", eventId.Value);
                }
                if (noticeId.HasValue)
                {
                    await ExecuteCleanupSqlAsync("DELETE FROM [comm].[Notices] WHERE [NoticeId] = @Id;", noticeId.Value);
                }
            }
        }

        private static SqlHelper CreateSqlHelper()
        {
            return new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
        }

        private static async Task<long> LookupUserIdAsync(string username)
        {
            await using var conn = new SqlConnection(LocalDbConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT TOP (1) [UserId] FROM [auth].[Users] WHERE [Username] = @Username;";
            cmd.Parameters.AddWithValue("@Username", username);
            var scalar = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(scalar, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static async Task ExecuteCleanupSqlAsync(string sql, long id)
        {
            await using var conn = new SqlConnection(LocalDbConnectionString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        private sealed class StaticOptionsMonitor<T> : IOptionsMonitor<T>
        {
            public StaticOptionsMonitor(T currentValue)
            {
                CurrentValue = currentValue;
            }

            public T CurrentValue { get; }

            public T Get(string? name) => CurrentValue;

            public IDisposable? OnChange(Action<T, string?> listener) => null;
        }
    }
}
