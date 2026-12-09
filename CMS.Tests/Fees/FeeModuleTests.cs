// Author: Anushka
// Date: 2026-12-03
// Purpose: Unit, API, and LocalDB tests for Module 09 Fees & Finance (HMAC webhook replay, cheque bounce contra, SEQUENCE receipts, IFeeDuesGateway).

using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.Business.Fees;
using CMS.Business.Reporting;
using CMS.DataAccess.Core;
using CMS.DataAccess.Fees;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Students;
using CMS.Models.Common;
using CMS.Models.Fees;
using CMS.Models.MasterData;
using CMS.Models.Students;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace CMS.Tests.Fees
{
    public sealed class FeeServiceTests
    {
        [Fact]
        public async Task ProcessVerifiedWebhook_RejectsBadSignatureAndHandlesValidSignature()
        {
            var repo = new Mock<IFeeRepository>();
            repo.Setup(r => r.ProcessWebhookPaymentAsync("evt_1", "Razorpay", It.IsAny<string>(), 10, 45000m, "ord_1", "pay_1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new WebhookProcessResultDto { IsDuplicate = 0, PaymentId = 55, ReceiptNo = "REC-FY26-010001" });

            var opts = Options.Create(new FeeOptions { WebhookSecret = "Test_Webhook_Secret_123" });
            var service = new FeeService(repo.Object, new QuestPdfDocumentRenderer(), new ClosedXmlExcelExporter(), null, null, opts);

            var payload = new PaymentWebhookPayload { EventId = "evt_1", GatewayName = "Razorpay", DemandId = 10, AmountInr = 45000m, OrderId = "ord_1", PaymentId = "pay_1" };
            var rawJson = JsonSerializer.Serialize(payload);
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes("Test_Webhook_Secret_123"));
            var goodSig = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawJson))).ToLowerInvariant();

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                service.ProcessVerifiedWebhookAsync(rawJson, "bad_sig", payload));

            var ok = await service.ProcessVerifiedWebhookAsync(rawJson, goodSig, payload);
            Assert.Equal(0, ok.IsDuplicate);
            Assert.Equal("REC-FY26-010001", ok.ReceiptNo);
        }

        [Fact]
        public async Task ExportTallyXml_ContainsRemoteIdAndVoucherAmount()
        {
            var repo = new Mock<IFeeRepository>();
            repo.Setup(r => r.ListPaymentsAsync(null, "Cleared", null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FeePaymentDto { PaymentId = 1, ReceiptNo = "REC-FY26-010001", EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", FeeCategory = "Tuition", FeeHeadCode = "TUIT-SEM1", PaymentMode = "Online", AmountInr = 45000.00m, ClearanceStatus = "Cleared", PaidAtUtc = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc) }
                });

            var service = new FeeService(repo.Object, new QuestPdfDocumentRenderer(), new ClosedXmlExcelExporter());
            var xml = await service.ExportTallyXmlAsync();
            Assert.Contains("REMOTEID=\"REC-FY26-010001\"", xml);
            Assert.Contains("45000.00", xml);
        }

        [Fact]
        public async Task RecordPayment_AllowsStudentAndMultiWardParentOnlineOnlyForOwnDemands()
        {
            var repo = new Mock<IFeeRepository>();
            repo.Setup(r => r.ListDemandsAsync(null, 1004, null, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { new StudentFeeDemandDto { DemandId = 11, StudentId = 1004, AmountInr = 2500m } });
            repo.Setup(r => r.ListDemandsAsync(null, null, null, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new StudentFeeDemandDto { DemandId = 11, StudentId = 1004, AmountInr = 2500m },
                    new StudentFeeDemandDto { DemandId = 22, StudentId = 1002, AmountInr = 4500m }
                });
            repo.Setup(r => r.RecordPaymentAsync(It.IsAny<RecordFeePaymentRequest>(), It.IsAny<long?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new RecordFeePaymentResultDto { ResultCode = 0, PaymentId = 99, ReceiptNo = "REC-FY26-000099" });

            var studentCtx = new Mock<ICurrentUserContext>();
            studentCtx.SetupGet(c => c.IsAuthenticated).Returns(true);
            studentCtx.SetupGet(c => c.UserId).Returns(40);
            studentCtx.SetupGet(c => c.StudentId).Returns(1004);
            studentCtx.SetupGet(c => c.WardStudentIds).Returns(Array.Empty<long>());
            studentCtx.Setup(c => c.IsInRole(It.IsAny<string>())).Returns<string>(r => r == SecurityConstants.STUDENT);
            studentCtx.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Contains(SecurityConstants.STUDENT));

            var studentService = new FeeService(repo.Object, new QuestPdfDocumentRenderer(), new ClosedXmlExcelExporter(), studentCtx.Object);
            var ownOk = await studentService.RecordPaymentAsync(new RecordFeePaymentRequest { DemandId = 11, AmountInr = 2500m, PaymentMode = "Online" });
            Assert.Equal("REC-FY26-000099", ownOk.ReceiptNo);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                studentService.RecordPaymentAsync(new RecordFeePaymentRequest { DemandId = 11, AmountInr = 2500m, PaymentMode = "Cash" }));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                studentService.RecordPaymentAsync(new RecordFeePaymentRequest { DemandId = 22, AmountInr = 4500m, PaymentMode = "Online" }));

            var parentCtx = new Mock<ICurrentUserContext>();
            parentCtx.SetupGet(c => c.IsAuthenticated).Returns(true);
            parentCtx.SetupGet(c => c.UserId).Returns(50);
            parentCtx.SetupGet(c => c.WardStudentIds).Returns(new long[] { 1001, 1002 });
            parentCtx.Setup(c => c.IsInRole(It.IsAny<string>())).Returns<string>(r => r == SecurityConstants.PARENT);
            parentCtx.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns<string[]>(roles => roles.Contains(SecurityConstants.PARENT));

            var parentService = new FeeService(repo.Object, new QuestPdfDocumentRenderer(), new ClosedXmlExcelExporter(), parentCtx.Object);
            var secondWardOk = await parentService.RecordPaymentAsync(new RecordFeePaymentRequest { DemandId = 22, AmountInr = 4500m, PaymentMode = "Online" });
            Assert.Equal("REC-FY26-000099", secondWardOk.ReceiptNo);

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                parentService.RecordPaymentAsync(new RecordFeePaymentRequest { DemandId = 11, AmountInr = 2500m, PaymentMode = "Online" }));
        }

        [Fact]
        public async Task FeeService_RemindersRefundsReceiptAndOutstandingFilter_WorkCorrectly()
        {
            var repo = new Mock<IFeeRepository>();
            repo.Setup(r => r.ListDemandsAsync(1, null, null, true, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new StudentFeeDemandDto { DemandId = 1, DemandNo = "DEM-1", StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", BalanceInr = 15000m, DemandStatus = "Pending" },
                    new StudentFeeDemandDto { DemandId = 2, DemandNo = "DEM-2", StudentId = 1002, EnrolmentNo = "VITM26CSE002", StudentName = "Priya Roy", BalanceInr = 0m, DemandStatus = "Paid" }
                });
            repo.Setup(r => r.ListDemandsAsync(1, null, null, false, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new StudentFeeDemandDto { DemandId = 1, DemandNo = "DEM-1", StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", FeeHeadCode = "TUITION", SourceModule = "Structure", AmountInr = 45000m, PaidAmountInr = 30000m, BalanceInr = 15000m, DemandStatus = "Partial" },
                    new StudentFeeDemandDto { DemandId = 2, DemandNo = "DEM-2", StudentId = 1002, EnrolmentNo = "VITM26CSE002", StudentName = "Priya Roy", FeeHeadCode = "TUITION", SourceModule = "Structure", AmountInr = 45000m, PaidAmountInr = 45000m, BalanceInr = 0m, DemandStatus = "Paid" }
                });
            repo.Setup(r => r.ListPaymentsAsync(null, null, null, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new FeePaymentDto { PaymentId = 77, ReceiptNo = "REC-77", DemandNo = "DEM-1", StudentId = 1001, EnrolmentNo = "VITM26CSE001", StudentName = "Rahul Sharma", FeeHeadCode = "TUITION", PaymentMode = "Online", ClearanceStatus = "Cleared", AmountInr = 30000m, PaidAtUtc = DateTime.UtcNow }
                });
            repo.Setup(r => r.SaveOrReviewRefundAsync(null, 77L, 5000m, "Excess payment", "Pending", null, It.IsAny<CancellationToken>())).ReturnsAsync(12L);
            repo.Setup(r => r.SaveOrReviewRefundAsync(12L, null, 0m, null, "Approved", 1L, It.IsAny<CancellationToken>())).ReturnsAsync(12L);

            var mstRepo = new Mock<IMasterDataRepository>();
            mstRepo.Setup(m => m.GetInstitutionProfileAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InstitutionProfileDto { InstitutionName = "Vidyasagar Institute of Technology and Management" });

            var stuRepo = new Mock<IStudentRepository>();
            stuRepo.Setup(s => s.GetStudentByIdAsync(1001, null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StudentProfileDto { StudentId = 1001, Email = "rahul@vitmkolkata.edu.in", Mobile = "+919830011223" });

            var dispatcher = new Mock<INotificationDispatcher>();
            dispatcher.Setup(d => d.EnqueueAsync(It.IsAny<NotificationDispatchRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(501L);

            var adminCtx = new Mock<ICurrentUserContext>();
            adminCtx.SetupGet(c => c.IsAuthenticated).Returns(true);
            adminCtx.SetupGet(c => c.UserId).Returns(1L);
            adminCtx.SetupGet(c => c.Username).Returns("admin");
            adminCtx.Setup(c => c.HasAnyRole(It.IsAny<string[]>())).Returns(true);

            var service = new FeeService(
                repo.Object,
                new QuestPdfDocumentRenderer(),
                new ClosedXmlExcelExporter(),
                adminCtx.Object,
                null,
                null,
                mstRepo.Object,
                stuRepo.Object,
                dispatcher.Object);

            var sent = await service.SendDueRemindersAsync(1);
            Assert.Equal(1, sent);
            dispatcher.Verify(d => d.EnqueueAsync(It.Is<NotificationDispatchRequest>(n => n.JobType == "FEE_DUE_REMINDER" && n.Channel == "EMAIL"), It.IsAny<CancellationToken>()), Times.Once);
            dispatcher.Verify(d => d.EnqueueAsync(It.Is<NotificationDispatchRequest>(n => n.JobType == "FEE_DUE_REMINDER" && n.Channel == "SMS"), It.IsAny<CancellationToken>()), Times.Once);

            var xlsx = await service.ExportOutstandingExcelAsync(1);
            Assert.True(xlsx.Length > 100);
            Assert.Equal((byte)'P', xlsx[0]);

            var refundId = await service.CreateRefundAsync(new CreateRefundRequest { PaymentId = 77L, AmountInr = 5000m, Reason = "Excess payment" });
            Assert.Equal(12L, refundId);
            Assert.Equal(12L, await service.ReviewRefundAsync(12L, new ReviewConcessionRequest { Status = "Approved" }));

            var receiptPdf = await service.RenderReceiptPdfAsync(77L);
            Assert.Equal((byte)'%', receiptPdf[0]);
        }
    }

    public sealed class FeeApiAndIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private const string LocalDbConnectionString = "Server=(localdb)\\MSSQLLocalDB;Database=CMS_Dev;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=True;";
        private readonly WebApplicationFactory<Program> _baseFactory;

        public FeeApiAndIntegrationTests(WebApplicationFactory<Program> baseFactory) => _baseFactory = baseFactory;

        [Fact]
        public async Task RazorpayWebhook_InvalidSignature_Returns401Unauthorized()
        {
            var repo = new Mock<IFeeRepository>(MockBehavior.Strict);
            using var factory = _baseFactory.WithWebHostBuilder(b =>
            {
                b.UseEnvironment("Testing");
                b.ConfigureServices(s =>
                {
                    s.RemoveAll<IFeeRepository>();
                    s.AddScoped(_ => repo.Object);
                });
            });

            using var client = factory.CreateClient();
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/fees/webhook/razorpay")
            {
                Content = new StringContent("{\"eventId\":\"evt_x\",\"demandId\":1,\"amountInr\":100}", Encoding.UTF8, "application/json")
            };
            req.Headers.Add("X-Razorpay-Signature", "invalidhex");

            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }

        [Fact]
        public async Task SeededFeesAndEligibility_AndChequeBounceLifecycle_WorkInLocalDb()
        {
            var helper = new SqlHelper(Options.Create(new DatabaseOptions { DefaultConnection = LocalDbConnectionString }));
            var repo = new SqlFeeRepository(helper);

            var rahulClear = await repo.CheckStudentEligibilityAsync(1001);
            var amitavaBlocked = await repo.CheckStudentEligibilityAsync(1003);
            Assert.True(rahulClear.IsCleared);
            Assert.False(amitavaBlocked.IsCleared);
            Assert.True(amitavaBlocked.OutstandingAmountInr > 0);

            var serviceDemand = await repo.CreateDemandFromServiceAsync(new ServiceFeeDemandRequest
            {
                StudentId = 1005,
                AcademicYearId = 1,
                SemesterNumber = 1,
                SourceModule = "Library",
                SourceRecordId = 998877,
                FeeHeadCode = "LIB-FINE",
                Description = "Integration test fine",
                AmountInr = 200.00m,
                DueDate = DateTime.UtcNow.Date.AddDays(5)
            });
            Assert.True(serviceDemand.DemandId > 0);

            long? payId = null;
            try
            {
                var payRes = await repo.RecordPaymentAsync(new RecordFeePaymentRequest
                {
                    DemandId = serviceDemand.DemandId,
                    AmountInr = 200.00m,
                    PaymentMode = "Cheque",
                    InstrumentNo = "CHQ-IT-991",
                    BankName = "SBI Kolkata"
                }, 1);
                Assert.Equal(0, payRes.ResultCode);
                payId = payRes.PaymentId;

                var pendingCheck = await repo.CheckStudentEligibilityAsync(1005);
                Assert.True(pendingCheck.HasUnclearedCheque);

                var bounceRows = await repo.UpdateChequeStatusAsync(payId!.Value, "Bounced", 500.00m);
                Assert.Equal(1, bounceRows);
            }
            finally
            {
                await using var conn = new SqlConnection(LocalDbConnectionString);
                await conn.OpenAsync();
                await using var cmd = new SqlCommand(
                    @"DELETE FROM [fee].[FeePayments] WHERE [PaymentId] = @PayId;
                      DELETE FROM [fee].[StudentFeeDemands] WHERE [SourceRecordId] = @PayId AND [SourceModule] = N'LateFine';
                      DELETE FROM [fee].[StudentFeeDemands] WHERE [DemandId] = @DemId;", conn);
                cmd.Parameters.AddWithValue("@PayId", (object?)payId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@DemId", serviceDemand.DemandId);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
